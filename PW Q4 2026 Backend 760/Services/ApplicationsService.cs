using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.Services;

/// <summary>
/// Postulaciones: postular con validaciones, documentos en Storage, cambios de estado por la empresa,
/// envío de oferta y notificaciones.
///
/// Garantías de integridad:
///  - El id de la postulación es "{studentId}_{positionId}": Firestore no permite dos documentos con el mismo id,
///    así que no pueden existir duplicados ni siquiera con dos solicitudes simultáneas.
///  - Toda la validación (duplicado, máximo 5 activas, cupos, práctica en curso) se repite dentro de una transacción.
///  - Cada cambio de estado, su historial con timestamp y su notificación se confirman juntos (atómico).
/// </summary>
public class ApplicationsService
{
    // Máximo de postulaciones activas permitidas por estudiante.
    public const int MaxActiveApplications = 5;
    // Tamaño máximo por documento adjunto: el del almacenamiento (900 KB, límite de Firestore por documento).
    private const long MaxFileBytes = StorageService.MaxBytes;

    /// <summary>El enunciado pide currículum y carta; el escenario 2 solo exige el currículum. Cambiar a true para exigir ambos.</summary>
    public static readonly bool CoverLetterRequired = false;

    // Extensiones permitidas y su tipo MIME (el MIME lo fija el servidor, no el cliente).
    private static readonly Dictionary<string, string> AllowedFileTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".doc"] = "application/msword",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
    };

    /// <summary>Cambios de estado permitidos a la empresa (la oferta se valida aparte).</summary>
    // Mapa de transiciones: estado actual -> estados a los que la empresa puede moverlo.
    private static readonly Dictionary<string, string[]> Transitions = new()
    {
        [ApplicationStatus.Enviada] = [ApplicationStatus.Preseleccionada, ApplicationStatus.Entrevista, ApplicationStatus.Rechazada],
        [ApplicationStatus.Preseleccionada] = [ApplicationStatus.Entrevista, ApplicationStatus.Rechazada],
        [ApplicationStatus.Entrevista] = [ApplicationStatus.Rechazada],
        [ApplicationStatus.Seleccionada] = [ApplicationStatus.Rechazada]   // la empresa retira la oferta
    };

    // Estados desde los que la empresa puede enviar una oferta.
    private static readonly string[] CanReceiveOffer =
        [ApplicationStatus.Enviada, ApplicationStatus.Preseleccionada, ApplicationStatus.Entrevista];

    // Dependencias inyectadas y referencias a las colecciones de Firestore que usa el servicio.
    private readonly FirebaseService _firebase;
    private readonly UserService _users;
    private readonly StorageService _storage;
    private readonly NotificationsService _notifications;

    private readonly CollectionReference _applications;
    private readonly CollectionReference _plazas;
    private readonly CollectionReference _internships;
    private readonly CollectionReference _companies;
    private readonly CollectionReference _usersCollection;

    // Constructor: guarda las dependencias y abre las colecciones necesarias.
    public ApplicationsService(FirebaseService firebase, UserService users, StorageService storage,
        NotificationsService notifications)
    {
        _firebase = firebase;
        _users = users;
        _storage = storage;
        _notifications = notifications;

        _applications = firebase.GetCollection(Collections.Applications);
        _plazas = firebase.GetCollection(Collections.Plazas);
        _internships = firebase.GetCollection(Collections.Internships);
        _companies = firebase.GetCollection(Collections.Companies);
        _usersCollection = firebase.GetCollection(Collections.Users);
    }

    // =====================================================================
    // Postular (estudiante)
    // =====================================================================

    // Flujo de postulación: valida -> sube archivos a Storage -> crea la postulación en una transacción.
    public async Task<ApplicationDto> ApplyAsync(Caller caller, ApplyDto dto)
    {
        // Solo un estudiante puede postular.
        if (caller.Role != Roles.Estudiante)
            throw AppException.Forbidden("Solo los estudiantes pueden postular.");

        // El currículum es obligatorio; la carta depende de CoverLetterRequired.
        var resume = dto.Resume ?? throw AppException.BadRequest("Debe adjuntar su currículum.");
        if (CoverLetterRequired && dto.CoverLetter is null)
            throw AppException.BadRequest("Debe adjuntar su carta de presentación.");

        // Valida tamaño y extensión de los archivos antes de tocar Firestore o Storage.
        var resumeExt = ValidateFile(resume, "currículum");
        var coverExt = dto.CoverLetter is null ? null : ValidateFile(dto.CoverLetter, "carta de presentación");

        // Carga el perfil del estudiante y verifica que esté activo y habilitado por la coordinación.
        var student = await _users.GetOrThrowAsync(caller.UserId);
        EnsureStudentCanApply(student);

        var positionId = dto.PositionId.Trim();
        // El id determinístico {studentId}_{positionId} impide duplicados a nivel de base de datos.
        var appRef = _applications.Document(BuildId(student.Id, positionId));

        // 1) Validación rápida ANTES de subir archivos (evita subir documentos de una postulación que se va a rechazar).
        await ValidateApplyAsync(student, positionId, appRef, r => r.GetSnapshotAsync(), q => q.GetSnapshotAsync());

        // 2) Subida a Storage: applications/documents/{id}/... (nombres únicos para no pisar archivos ajenos).
        // Lista de archivos subidos, para borrarlos si algo falla después.
        var uploaded = new List<string>();
        try
        {
            // Carpeta de Storage de esta postulación (según el enunciado: /applications/documents/).
            var folder = $"applications/documents/{appRef.Id}";
            var resumePath = await UploadAsync($"{folder}/resume_{Guid.NewGuid():N}{resumeExt}", resume, resumeExt);
            uploaded.Add(resumePath);

            string? coverPath = null;
            if (dto.CoverLetter is not null && coverExt is not null)
            {
                coverPath = await UploadAsync($"{folder}/cover-letter_{Guid.NewGuid():N}{coverExt}", dto.CoverLetter, coverExt);
                uploaded.Add(coverPath);
            }

            // 3) Transacción: se revalida todo y se crea la postulación junto con la notificación a la empresa.
            // Transacción de Firestore: primero todas las lecturas y al final las escrituras; se reintenta sola si hay conflicto.
            var application = await _firebase.Db.RunTransactionAsync(async transaction =>
            {
                // Revalida dentro de la transacción: si otro proceso cambió cupos o postulaciones, aquí se detecta.
                var (position, ownerUserId) = await ValidateApplyAsync(student, positionId, appRef,
                    r => transaction.GetSnapshotAsync(r), q => transaction.GetSnapshotAsync(q));

                var now = DateTime.UtcNow;
                // Documento de la postulación, con título de plaza y nombre de empresa guardados para listar sin lecturas extra.
                var app = new Application
                {
                    Id = appRef.Id,
                    StudentId = student.Id,
                    StudentName = student.FullName,
                    PositionId = position.Id,
                    PositionTitle = position.Title,
                    CompanyId = position.CompanyId,
                    CompanyName = position.CompanyName,
                    Status = ApplicationStatus.Enviada,
                    ResumePath = resumePath,
                    CoverLetterPath = coverPath,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                // Primer registro del historial de estados (trazabilidad con fecha y autor).
                app.StatusHistory.Add(new StatusChange
                {
                    Status = ApplicationStatus.Enviada,
                    ChangedBy = student.Id,
                    At = now,
                    Comment = "Postulación enviada"
                });

                // Create falla si el documento ya existe: segunda barrera contra duplicados.
                transaction.Create(appRef, app);

                // Avisa a la empresa de la nueva postulación (se confirma junto con la postulación).
                if (ownerUserId is not null)
                {
                    _notifications.Stage(transaction, ownerUserId, NotificationType.NuevaPostulacion,
                        "Nueva postulación",
                        $"{student.FullName} postuló a la plaza \"{position.Title}\".",
                        app.Id, position.Id);
                }
                return app;
            });

            return ApplicationDto.From(application);
        }
        catch
        {
            // Si algo falló, se eliminan los archivos subidos para no dejar archivos huérfanos en Storage.
            await _storage.DeleteQuietlyAsync(uploaded);
            throw;
        }
    }

    // Reglas del perfil del estudiante: cuenta activa, habilitado para prácticas y con carrera asignada.
    private static void EnsureStudentCanApply(User student)
    {
        if (!student.IsActive)
            throw AppException.Forbidden("Su cuenta está desactivada.");
        if (!student.IsEnabledForInternship)
            throw AppException.Forbidden("Aún no ha sido habilitado por la coordinación para postular a prácticas.");
        if (string.IsNullOrWhiteSpace(student.Career))
            throw AppException.Forbidden("Su perfil no tiene una carrera asignada. Contacte a la coordinación.");
    }

    /// <summary>
    /// Reglas de negocio de una postulación. Se ejecuta fuera de la transacción (validación rápida)
    /// y otra vez dentro de ella (validación definitiva) mediante los lectores recibidos.
    /// </summary>
    private async Task<(Plazas Position, string? OwnerUserId)> ValidateApplyAsync(
        User student, string positionId, DocumentReference appRef,
        Func<DocumentReference, Task<DocumentSnapshot>> getDoc,
        Func<Query, Task<QuerySnapshot>> getQuery)
    {
        // No postular dos veces a la misma plaza (se muestra el estado de la existente).
        var existingSnap = await getDoc(appRef);
        if (existingSnap.Exists)
        {
            var existing = existingSnap.ConvertTo<Application>();
            throw AppException.Conflict(
                $"Ya postuló a esta plaza. El estado actual de su postulación es: {existing.Status}.");
        }

        // Lee la plaza y valida que esté publicada, sea de la carrera del estudiante y tenga cupos.
        var positionSnap = await getDoc(_plazas.Document(positionId));
        if (!positionSnap.Exists) throw AppException.NotFound("Plaza no encontrada.");
        var position = positionSnap.ConvertTo<Plazas>();

        if (position.Status != PlazasStatus.Publicada)
            throw AppException.Conflict("La plaza no está disponible para postulaciones.");
        if (RequerimientosCarreraService.ToId(position.Career) != RequerimientosCarreraService.ToId(student.Career))
            throw AppException.Forbidden($"Esta plaza es para estudiantes de {position.Career}.");
        if (position.FilledSlots >= position.TotalSlots)
            throw AppException.Conflict("La plaza ya no tiene cupos disponibles.");

        // Máximo 5 postulaciones activas a la vez.
        var active = await getQuery(_applications
            .WhereEqualTo(nameof(Application.StudentId), student.Id)
            .WhereIn(nameof(Application.Status), ApplicationStatus.Active));
        if (active.Count >= MaxActiveApplications)
            throw AppException.Conflict(
                $"Ya tiene {MaxActiveApplications} postulaciones activas. Espere una respuesta antes de postular a otra plaza.");

        // Un estudiante con práctica en curso no puede seguir postulando.
        // Con una práctica en curso no se puede seguir postulando.
        var inProgress = await getQuery(_internships
            .WhereEqualTo(nameof(Internship.StudentId), student.Id)
            .WhereEqualTo(nameof(Internship.Status), InternshipStatus.EnCurso));
        if (inProgress.Count > 0)
            throw AppException.Conflict("Ya tiene una práctica en curso, no puede postular a otras plazas.");

        // La empresa debe estar activa y aprobada; de aquí sale el usuario al que se notifica.
        var companySnap = await getDoc(_companies.Document(position.CompanyId));
        string? ownerUserId = null;
        if (companySnap.Exists)
        {
            var company = companySnap.ConvertTo<Company>();
            if (!company.IsActive || company.Status != CompanyStatus.Aprobada)
                throw AppException.Conflict("La empresa de esta plaza no está disponible.");
            ownerUserId = string.IsNullOrWhiteSpace(company.OwnerUserId) ? null : company.OwnerUserId;
        }

        return (position, ownerUserId);
    }

    // =====================================================================
    // Cambios de estado y oferta (empresa)
    // =====================================================================

    /// <summary>Preseleccionada, Entrevista o Rechazada. Notifica al estudiante.</summary>
    public async Task<ApplicationDto> ChangeStatusAsync(Caller caller, string id, string newStatus, string? comment)
    {
        // Referencia al documento de la postulación.
        var appRef = _applications.Document(id);

        // Transacción de Firestore: primero todas las lecturas y al final las escrituras; se reintenta sola si hay conflicto.
        var application = await _firebase.Db.RunTransactionAsync(async transaction =>
        {
            var snapshot = await transaction.GetSnapshotAsync(appRef);
            if (!snapshot.Exists) throw AppException.NotFound("Postulación no encontrada.");
            var app = snapshot.ConvertTo<Application>();

            // Solo la empresa dueña de la plaza puede gestionar esta postulación.
            EnsureCompanyOwns(caller, app);

            // Solo se permiten las transiciones definidas en el mapa Transitions.
            if (!Transitions.TryGetValue(app.Status, out var allowed) || !allowed.Contains(newStatus))
                throw AppException.Conflict(
                    $"No se puede cambiar una postulación de {app.Status} a {newStatus}.");

            // Actualiza estado, fecha e historial en memoria y lo escribe dentro de la transacción.
            ApplyStatus(app, newStatus, caller.UserId, comment);
            transaction.Set(appRef, app);

            // Arma el texto de la notificación y la agrega a la misma transacción (todo o nada).
            var (title, message) = BuildStatusMessage(app, newStatus, comment);
            _notifications.Stage(transaction, app.StudentId, NotificationType.EstadoPostulacion,
                title, message, app.Id, app.PositionId);
            return app;
        });

        return ApplicationDto.From(application);
    }

    /// <summary>Selecciona al candidato y le envía la oferta (estado Seleccionada). Notifica al estudiante.</summary>
    public async Task<ApplicationDto> SendOfferAsync(Caller caller, string id, string? message)
    {
        // Referencia al documento de la postulación.
        var appRef = _applications.Document(id);

        // Transacción de Firestore: primero todas las lecturas y al final las escrituras; se reintenta sola si hay conflicto.
        var application = await _firebase.Db.RunTransactionAsync(async transaction =>
        {
            // ---- lecturas ----
            var snapshot = await transaction.GetSnapshotAsync(appRef);
            if (!snapshot.Exists) throw AppException.NotFound("Postulación no encontrada.");
            var app = snapshot.ConvertTo<Application>();

            // Solo la empresa dueña de la plaza puede gestionar esta postulación.
            EnsureCompanyOwns(caller, app);

            // Solo se puede ofertar desde Enviada, Preseleccionada o Entrevista.
            if (!CanReceiveOffer.Contains(app.Status))
                throw AppException.Conflict(
                    $"No se puede enviar una oferta a una postulación en estado {app.Status}.");

            // La plaza debe seguir abierta y con cupos disponibles.
            var positionSnap = await transaction.GetSnapshotAsync(_plazas.Document(app.PositionId));
            if (!positionSnap.Exists) throw AppException.NotFound("La plaza de esta postulación ya no existe.");
            var position = positionSnap.ConvertTo<Plazas>();
            if (position.Status is PlazasStatus.Cerrada or PlazasStatus.Suspendida)
                throw AppException.Conflict($"La plaza está {position.Status.ToLowerInvariant()}, no se pueden enviar ofertas.");
            if (position.FilledSlots >= position.TotalSlots)
                throw AppException.Conflict("La plaza ya no tiene cupos disponibles.");

            // El estudiante debe seguir activo y habilitado.
            var studentSnap = await transaction.GetSnapshotAsync(_usersCollection.Document(app.StudentId));
            if (!studentSnap.Exists) throw AppException.NotFound("El estudiante ya no existe.");
            var student = studentSnap.ConvertTo<User>();
            if (!student.IsActive || !student.IsEnabledForInternship)
                throw AppException.Conflict("El estudiante ya no está habilitado para realizar la práctica.");

            // No se ofrece a quien ya tiene una práctica en curso.
            var inProgress = await transaction.GetSnapshotAsync(_internships
                .WhereEqualTo(nameof(Internship.StudentId), app.StudentId)
                .WhereEqualTo(nameof(Internship.Status), InternshipStatus.EnCurso));
            if (inProgress.Count > 0)
                throw AppException.Conflict("El estudiante ya tiene una práctica en curso.");

            // ---- escrituras ----
            ApplyStatus(app, ApplicationStatus.Seleccionada, caller.UserId,
                string.IsNullOrWhiteSpace(message) ? "Oferta de práctica enviada" : message.Trim());
            // Guarda en qué momento se envió la oferta.
            app.OfferSentAt = app.UpdatedAt;
            transaction.Set(appRef, app);

            // Texto de la notificación de oferta (incluye el mensaje opcional de la empresa).
            var body = $"{app.CompanyName} le ofrece la práctica \"{app.PositionTitle}\". Puede aceptarla o rechazarla desde sus postulaciones.";
            if (!string.IsNullOrWhiteSpace(message)) body += $" Mensaje de la empresa: {message.Trim()}";

            _notifications.Stage(transaction, app.StudentId, NotificationType.OfertaRecibida,
                "¡Recibió una oferta de práctica!", body, app.Id, app.PositionId);
            return app;
        });

        return ApplicationDto.From(application);
    }

    // =====================================================================
    // Consultas
    // =====================================================================

    /// <summary>Postulaciones del estudiante autenticado (solo ve las propias).</summary>
    public async Task<List<ApplicationDto>> ListMineAsync(Caller caller)
    {
        // Consulta por estudiante: cada uno solo ve sus propias postulaciones.
        var snapshot = await _applications
            .WhereEqualTo(nameof(Application.StudentId), caller.UserId)
            .GetSnapshotAsync();

        return snapshot.Documents
            .Select(d => d.ConvertTo<Application>())
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => ApplicationDto.From(a))
            .ToList();
    }

    /// <summary>Empresa: postulaciones de SUS plazas. Administrador: todas. Filtros opcionales por plaza y estado.</summary>
    public async Task<List<ApplicationDto>> ListAsync(Caller caller, string? positionId, string? status)
    {
        // Se parte de toda la colección y se agregan filtros según el rol y los parámetros.
        Query query = _applications;

        // La empresa solo ve las postulaciones de sus plazas; el admin ve todas; los demás no tienen acceso.
        switch (caller.Role)
        {
            case Roles.Empresa:
                var companyId = caller.CompanyId
                                ?? throw AppException.Forbidden("Su cuenta no está asociada a una empresa.");
                query = query.WhereEqualTo(nameof(Application.CompanyId), companyId);
                break;
            case Roles.Admin:
                break;
            default:
                throw AppException.Forbidden("No tiene acceso a esta información.");
        }

        if (!string.IsNullOrWhiteSpace(positionId))
            query = query.WhereEqualTo(nameof(Application.PositionId), positionId.Trim());
        if (!string.IsNullOrWhiteSpace(status))
            query = query.WhereEqualTo(nameof(Application.Status), status.Trim());

        var snapshot = await query.GetSnapshotAsync();
        var list = snapshot.Documents
            .Select(d => d.ConvertTo<Application>())
            .OrderByDescending(a => a.CreatedAt)
            .ToList();

        // Carga de una sola vez los perfiles de los estudiantes para mostrarlos a la empresa.
        var students = await LoadStudentsAsync(list.Select(a => a.StudentId));
        return list.Select(a => ApplicationDto.From(a, students.GetValueOrDefault(a.StudentId))).ToList();
    }

    public async Task<ApplicationDto> GetAsync(Caller caller, string id)
    {
        var app = await GetOrThrowAsync(id);
        EnsureCanView(caller, app);

        // El perfil del estudiante solo se expone a la empresa y al administrador.
        User? profile = caller.Role == Roles.Estudiante ? null : await _users.GetByIdAsync(app.StudentId);
        return ApplicationDto.From(app, profile);
    }

    /// <summary>Devuelve el archivo adjunto (kind = resume | cover-letter) con control de acceso por rol.</summary>
    public async Task<(MemoryStream Content, string ContentType, string FileName)> GetDocumentAsync(
        Caller caller, string id, string kind)
    {
        var app = await GetOrThrowAsync(id);
        EnsureCanView(caller, app);

        // Elige qué archivo se pidió: currículum (resume) o carta (cover-letter).
        var (path, label) = kind.ToLowerInvariant() switch
        {
            "resume" => (app.ResumePath, "curriculum"),
            "cover-letter" => (app.CoverLetterPath, "carta-presentacion"),
            _ => throw AppException.BadRequest("El documento debe ser 'resume' o 'cover-letter'.")
        };
        if (string.IsNullOrWhiteSpace(path))
            throw AppException.NotFound("La postulación no tiene este documento.");

        // Descarga el archivo desde Firebase Storage.
        var (content, contentType) = await _storage.DownloadAsync(path);
        return (content, contentType, $"{label}{Path.GetExtension(path)}");
    }

    // Lee una postulación o lanza 404 si no existe.
    private async Task<Application> GetOrThrowAsync(string id)
    {
        var snapshot = await _applications.Document(id).GetSnapshotAsync();
        return snapshot.Exists
            ? snapshot.ConvertTo<Application>()
            : throw AppException.NotFound("Postulación no encontrada.");
    }

    // Lectura por lotes (una sola ida a Firestore) de los usuarios, indexados por id.
    private async Task<Dictionary<string, User>> LoadStudentsAsync(IEnumerable<string> ids)
    {
        var refs = ids.Distinct().Select(id => _usersCollection.Document(id)).ToList();
        if (refs.Count == 0) return new();

        var snapshots = await _firebase.Db.GetAllSnapshotsAsync(refs);
        return snapshots.Where(s => s.Exists).Select(s => s.ConvertTo<User>()).ToDictionary(u => u.Id);
    }

    // =====================================================================
    // Utilidades
    // =====================================================================

    // Id determinístico de la postulación: estudiante + plaza.
    private static string BuildId(string studentId, string positionId) => $"{studentId}_{positionId}";

    // Control de acceso: la empresa del token debe ser la dueña de la postulación.
    private static void EnsureCompanyOwns(Caller caller, Application app)
    {
        if (caller.Role != Roles.Empresa || string.IsNullOrEmpty(caller.CompanyId) || caller.CompanyId != app.CompanyId)
            throw AppException.Forbidden("Solo la empresa dueña de la plaza puede gestionar esta postulación.");
    }

    // Control de lectura: admin todo, estudiante lo suyo y empresa lo de sus plazas.
    private static void EnsureCanView(Caller caller, Application app)
    {
        var allowed = caller.Role switch
        {
            Roles.Admin => true,
            Roles.Estudiante => app.StudentId == caller.UserId,
            Roles.Empresa => !string.IsNullOrEmpty(caller.CompanyId) && app.CompanyId == caller.CompanyId,
            _ => false
        };
        if (!allowed) throw AppException.Forbidden("No tiene acceso a esta postulación.");
    }

    // Cambia el estado y agrega al historial quién lo hizo, cuándo y con qué comentario.
    private static void ApplyStatus(Application app, string status, string changedBy, string? comment)
    {
        var now = DateTime.UtcNow;
        app.Status = status;
        app.UpdatedAt = now;
        app.StatusHistory.Add(new StatusChange
        {
            Status = status,
            ChangedBy = changedBy,
            At = now,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim()
        });
    }

    // Genera el título y el mensaje de la notificación según el nuevo estado.
    private static (string Title, string Message) BuildStatusMessage(Application app, string status, string? comment)
    {
        var detail = string.IsNullOrWhiteSpace(comment) ? string.Empty : $" Comentario: {comment.Trim()}";
        return status switch
        {
            ApplicationStatus.Preseleccionada => ("Postulación preseleccionada",
                $"{app.CompanyName} preseleccionó su postulación a \"{app.PositionTitle}\".{detail}"),
            ApplicationStatus.Entrevista => ("Fue citado a entrevista",
                $"{app.CompanyName} lo citó a entrevista para \"{app.PositionTitle}\".{detail}"),
            ApplicationStatus.Rechazada => ("Postulación rechazada",
                $"{app.CompanyName} no continuará con su postulación a \"{app.PositionTitle}\".{detail}"),
            _ => ("Estado de postulación actualizado",
                $"Su postulación a \"{app.PositionTitle}\" ahora está en estado {status}.{detail}")
        };
    }

    // Valida que el archivo no esté vacío, no pase de 5 MB y sea PDF/DOC/DOCX; devuelve la extensión.
    private static string ValidateFile(IFormFile file, string label)
    {
        if (file.Length == 0)
            throw AppException.BadRequest($"El archivo de {label} está vacío.");
        if (file.Length > MaxFileBytes)
            throw AppException.BadRequest($"El archivo de {label} no puede superar los {MaxFileBytes / 1024} KB.");

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedFileTypes.ContainsKey(ext))
            throw AppException.BadRequest($"El archivo de {label} debe ser PDF, DOC o DOCX.");

        return ext.ToLowerInvariant();
    }

    // Sube un IFormFile a Storage usando el MIME que corresponde a su extensión.
    private async Task<string> UploadAsync(string objectName, IFormFile file, string extension)
    {
        await using var stream = file.OpenReadStream();
        return await _storage.UploadAsync(objectName, stream, AllowedFileTypes[extension]);
    }
}
