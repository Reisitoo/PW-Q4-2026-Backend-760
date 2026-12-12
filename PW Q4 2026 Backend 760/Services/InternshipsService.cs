using System.Security.Cryptography;
using System.Text;
using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.Services;

/// <summary>
/// Aceptar oferta y prácticas: aceptación con control de cupos en transacción, cancelación atómica de las
/// demás postulaciones, cierre automático de la plaza, una sola práctica activa y cierre de la práctica
/// con constancia en Storage.
///
/// Garantías de integridad:
///  - Todo lo que cambia al aceptar (postulación, práctica, cupo de la plaza, postulaciones canceladas,
///    notificación) se confirma en UNA transacción de Firestore: o se aplica todo o no se aplica nada.
///  - Dos estudiantes que aceptan el último cupo a la vez: ambos leen y escriben el documento de la plaza,
///    Firestore los serializa y el segundo se encuentra la plaza llena (409).
///  - El id de la práctica es el de la postulación, así que una oferta no puede generar dos prácticas.
///  - Dos aceptaciones simultáneas del mismo estudiante se serializan porque ambas escriben el documento
///    del estudiante y las postulaciones activas del otro; la segunda ya no encuentra su oferta vigente.
/// </summary>
public class InternshipsService
{
    private readonly FirebaseService _firebase;
    private readonly StorageService _storage;
    private readonly NotificationsService _notifications;

    // Colecciones de Firestore que usa el servicio.
    private readonly CollectionReference _applications;
    private readonly CollectionReference _plazas;
    private readonly CollectionReference _internships;
    private readonly CollectionReference _companies;
    private readonly CollectionReference _usersCollection;
    private readonly CollectionReference _careers;
    private readonly CollectionReference _logEntries;

    public InternshipsService(FirebaseService firebase, StorageService storage, NotificationsService notifications)
    {
        _firebase = firebase;
        _storage = storage;
        _notifications = notifications;

        _applications = firebase.GetCollection(Collections.Applications);
        _plazas = firebase.GetCollection(Collections.Plazas);
        _internships = firebase.GetCollection(Collections.Internships);
        _companies = firebase.GetCollection(Collections.Companies);
        _usersCollection = firebase.GetCollection(Collections.Users);
        _careers = firebase.GetCollection(RequerimientosCarreraService.CollectionName);
        _logEntries = firebase.GetCollection(Collections.LogEntries);
    }

    // =====================================================================
    // Aceptar / rechazar oferta (estudiante)
    // =====================================================================

    /// <summary>
    /// El estudiante acepta la oferta: crea la práctica EnCurso, descuenta un cupo de la plaza
    /// (la cierra si era el último), cancela sus demás postulaciones activas y avisa a la empresa.
    /// </summary>
    public async Task<InternshipDto> AcceptOfferAsync(Caller caller, string applicationId)
    {
        if (caller.Role != Roles.Estudiante)
            throw AppException.Forbidden("Solo los estudiantes pueden aceptar ofertas.");

        var appRef = _applications.Document(applicationId);
        var studentRef = _usersCollection.Document(caller.UserId);

        // Transacción de Firestore: primero todas las lecturas y al final las escrituras;
        // si otro proceso toca los mismos documentos, se reintenta sola.
        var internship = await _firebase.Db.RunTransactionAsync(async transaction =>
        {
            // ---------------- LECTURAS ----------------

            // La postulación debe existir, ser del estudiante y tener la oferta vigente (Seleccionada).
            var appSnap = await transaction.GetSnapshotAsync(appRef);
            if (!appSnap.Exists) throw AppException.NotFound("Postulación no encontrada.");
            var app = appSnap.ConvertTo<Application>();
            if (app.StudentId != caller.UserId)
                throw AppException.Forbidden("Esta oferta no le pertenece.");
            if (app.Status != ApplicationStatus.Seleccionada)
                throw AppException.Conflict(
                    $"Solo se puede aceptar una oferta vigente (estado Seleccionada); esta postulación está en estado {app.Status}.");

            // El estudiante debe seguir activo y habilitado por la coordinación.
            var studentSnap = await transaction.GetSnapshotAsync(studentRef);
            if (!studentSnap.Exists) throw AppException.NotFound("Estudiante no encontrado.");
            var student = studentSnap.ConvertTo<User>();
            if (!student.IsActive || !student.IsEnabledForInternship)
                throw AppException.Forbidden("Su cuenta no está habilitada para realizar la práctica.");

            // Plaza: se lee en la transacción para controlar los cupos sin condiciones de carrera.
            var positionRef = _plazas.Document(app.PositionId);
            var positionSnap = await transaction.GetSnapshotAsync(positionRef);
            if (!positionSnap.Exists) throw AppException.NotFound("La plaza de esta oferta ya no existe.");
            var position = positionSnap.ConvertTo<Plazas>();

            // Una sola práctica activa por estudiante.
            var activeInternships = await transaction.GetSnapshotAsync(_internships
                .WhereEqualTo(nameof(Internship.StudentId), caller.UserId)
                .WhereEqualTo(nameof(Internship.Status), InternshipStatus.EnCurso));
            if (activeInternships.Count > 0)
                throw AppException.Conflict("Ya tiene una práctica en curso; no puede aceptar otra oferta.");

            // Postulaciones activas del estudiante (incluye la que se acepta): las demás se cancelarán.
            var activeApplications = await transaction.GetSnapshotAsync(_applications
                .WhereEqualTo(nameof(Application.StudentId), caller.UserId)
                .WhereIn(nameof(Application.Status), ApplicationStatus.Active));

            // Horas requeridas de la carrera (las define la coordinación).
            var careerSnap = await transaction.GetSnapshotAsync(
                _careers.Document(RequerimientosCarreraService.ToId(student.Career ?? position.Career)));
            if (!careerSnap.Exists)
                throw AppException.Conflict("La coordinación aún no ha definido las horas requeridas para su carrera.");
            var requirement = careerSnap.ConvertTo<RequerimientosCarrera>();

            // Empresa dueña de la plaza: de aquí sale el usuario al que se le notifica.
            var companySnap = await transaction.GetSnapshotAsync(_companies.Document(app.CompanyId));
            var ownerUserId = companySnap.Exists ? companySnap.ConvertTo<Company>().OwnerUserId : null;

            // Reglas de cupo: se valida con los datos leídos dentro de la transacción.
            if (position.FilledSlots >= position.TotalSlots)
                throw AppException.Conflict("La plaza ya no tiene cupos disponibles.");
            if (position.Status != PlazasStatus.Publicada)
                throw AppException.Conflict($"La plaza ya no está disponible (estado: {position.Status}).");

            // ---------------- ESCRITURAS ----------------
            var now = DateTime.UtcNow;

            // 1) Práctica en curso. Su id es el de la postulación: una oferta nunca genera dos prácticas.
            var newInternship = new Internship
            {
                Id = app.Id,
                StudentId = student.Id,
                StudentName = student.FullName,
                Career = student.Career ?? position.Career,
                PositionId = position.Id,
                PositionTitle = position.Title,
                CompanyId = position.CompanyId,
                CompanyName = position.CompanyName,
                ApplicationId = app.Id,
                RequiredHours = requirement.RequiredHours,
                Status = InternshipStatus.EnCurso,
                StartedAt = now,
                CreatedAt = now,
                UpdatedAt = now
            };
            newInternship.StatusHistory.Add(new StatusChange
            {
                Status = InternshipStatus.EnCurso,
                ChangedBy = caller.UserId,
                At = now,
                Comment = "Práctica iniciada al aceptar la oferta"
            });
            transaction.Create(_internships.Document(app.Id), newInternship);

            // 2) La postulación aceptada pasa a Aceptada (con historial).
            ChangeApplicationStatus(app, ApplicationStatus.Aceptada, caller.UserId, "Oferta aceptada por el estudiante");
            transaction.Set(appRef, app);

            // 3) Cancelación atómica de las demás postulaciones activas del estudiante.
            foreach (var doc in activeApplications.Documents)
            {
                if (doc.Id == app.Id) continue;
                var other = doc.ConvertTo<Application>();
                ChangeApplicationStatus(other, ApplicationStatus.Cancelada, caller.UserId,
                    "Cancelada automáticamente: el estudiante aceptó otra oferta");
                transaction.Set(doc.Reference, other);
            }

            // 4) Cupo de la plaza: se descuenta uno y, si era el último, la plaza se cierra automáticamente.
            position.FilledSlots += 1;
            position.UpdatedAt = now;
            var closedAutomatically = position.FilledSlots >= position.TotalSlots;
            if (closedAutomatically)
            {
                position.Status = PlazasStatus.Cerrada;
                position.StatusHistory.Add(new StatusChange
                {
                    Status = PlazasStatus.Cerrada,
                    ChangedBy = caller.UserId,
                    At = now,
                    Comment = "Cierre automático: se ocuparon todos los cupos"
                });
            }
            transaction.Set(positionRef, position);

            // 5) "Candado" del estudiante: al escribir su documento, dos aceptaciones simultáneas se serializan.
            transaction.Update(studentRef, new Dictionary<string, object> { [nameof(User.UpdatedAt)] = now });

            // 6) Notificación a la empresa, confirmada junto con todo lo anterior.
            if (!string.IsNullOrWhiteSpace(ownerUserId))
            {
                var message = $"{student.FullName} aceptó la oferta para \"{position.Title}\".";
                if (closedAutomatically) message += " La plaza completó sus cupos y se cerró automáticamente.";
                _notifications.Stage(transaction, ownerUserId, NotificationType.OfertaAceptada,
                    "Oferta aceptada", message, app.Id, position.Id);
            }

            return newInternship;
        });

        return InternshipDto.From(internship);
    }

    /// <summary>El estudiante rechaza la oferta: la postulación pasa a Declinada y se avisa a la empresa.</summary>
    public async Task<ApplicationDto> DeclineOfferAsync(Caller caller, string applicationId, string? comment)
    {
        if (caller.Role != Roles.Estudiante)
            throw AppException.Forbidden("Solo los estudiantes pueden rechazar ofertas.");

        var appRef = _applications.Document(applicationId);

        var application = await _firebase.Db.RunTransactionAsync(async transaction =>
        {
            // Lecturas: la postulación y la empresa (para saber a quién notificar).
            var appSnap = await transaction.GetSnapshotAsync(appRef);
            if (!appSnap.Exists) throw AppException.NotFound("Postulación no encontrada.");
            var app = appSnap.ConvertTo<Application>();

            if (app.StudentId != caller.UserId)
                throw AppException.Forbidden("Esta oferta no le pertenece.");
            if (app.Status != ApplicationStatus.Seleccionada)
                throw AppException.Conflict(
                    $"Solo se puede rechazar una oferta vigente (estado Seleccionada); esta postulación está en estado {app.Status}.");

            var companySnap = await transaction.GetSnapshotAsync(_companies.Document(app.CompanyId));
            var ownerUserId = companySnap.Exists ? companySnap.ConvertTo<Company>().OwnerUserId : null;

            // Escrituras: nuevo estado con historial y notificación a la empresa.
            ChangeApplicationStatus(app, ApplicationStatus.Declinada, caller.UserId,
                string.IsNullOrWhiteSpace(comment) ? "Oferta rechazada por el estudiante" : comment.Trim());
            transaction.Set(appRef, app);

            if (!string.IsNullOrWhiteSpace(ownerUserId))
            {
                _notifications.Stage(transaction, ownerUserId, NotificationType.OfertaRechazada,
                    "Oferta rechazada",
                    $"{app.StudentName} rechazó la oferta para \"{app.PositionTitle}\".",
                    app.Id, app.PositionId);
            }
            return app;
        });

        return ApplicationDto.From(application);
    }

    // =====================================================================
    // Consultas
    // =====================================================================

    /// <summary>Prácticas del estudiante autenticado (solo ve las propias).</summary>
    public async Task<List<InternshipDto>> ListMineAsync(Caller caller)
    {
        var snapshot = await _internships
            .WhereEqualTo(nameof(Internship.StudentId), caller.UserId)
            .GetSnapshotAsync();

        return snapshot.Documents
            .Select(d => d.ConvertTo<Internship>())
            .OrderByDescending(i => i.StartedAt)
            .Select(i => InternshipDto.From(i))
            .ToList();
    }

    /// <summary>Empresa: prácticas de SUS plazas. Administrador: todas. Filtro opcional por estado.</summary>
    public async Task<List<InternshipDto>> ListAsync(Caller caller, string? status)
    {
        Query query = _internships;

        // La empresa solo ve lo suyo; el admin ve todo; el resto no tiene acceso.
        switch (caller.Role)
        {
            case Roles.Empresa:
                var companyId = caller.CompanyId
                                ?? throw AppException.Forbidden("Su cuenta no está asociada a una empresa.");
                query = query.WhereEqualTo(nameof(Internship.CompanyId), companyId);
                break;
            case Roles.Admin:
                break;
            default:
                throw AppException.Forbidden("No tiene acceso a esta información.");
        }

        if (!string.IsNullOrWhiteSpace(status))
            query = query.WhereEqualTo(nameof(Internship.Status), status.Trim());

        var snapshot = await query.GetSnapshotAsync();
        return snapshot.Documents
            .Select(d => d.ConvertTo<Internship>())
            .OrderByDescending(i => i.StartedAt)
            .Select(i => InternshipDto.From(i))
            .ToList();
    }

    /// <summary>Detalle de una práctica, con las horas validadas calculadas desde la bitácora.</summary>
    public async Task<InternshipDto> GetAsync(Caller caller, string id)
    {
        var internship = await GetOrThrowAsync(id);
        EnsureCanView(caller, internship);

        var validated = await ValidatedHoursAsync(id, q => q.GetSnapshotAsync());
        return InternshipDto.From(internship, validated);
    }

    // =====================================================================
    // Evaluación final (empresa) y cierre (administrador)
    // =====================================================================

    /// <summary>La empresa registra (o corrige, mientras la práctica siga en curso) la evaluación final.</summary>
    public async Task<InternshipDto> RegisterEvaluationAsync(Caller caller, string id, string evaluation, double score)
    {
        var internshipRef = _internships.Document(id);

        var internship = await _firebase.Db.RunTransactionAsync(async transaction =>
        {
            var snapshot = await transaction.GetSnapshotAsync(internshipRef);
            if (!snapshot.Exists) throw AppException.NotFound("Práctica no encontrada.");
            var current = snapshot.ConvertTo<Internship>();

            // Solo la empresa dueña de la plaza puede evaluar, y solo mientras la práctica no esté cerrada.
            EnsureCompanyOwns(caller, current);
            if (current.Status != InternshipStatus.EnCurso)
                throw AppException.Conflict("La práctica ya fue finalizada; no se puede modificar la evaluación.");
            
            // La evaluación final solo se registra cuando las horas validadas completan las requeridas.
            var validatedHours = await ValidatedHoursAsync(id, q => transaction.GetSnapshotAsync(q));
            if (validatedHours < current.RequiredHours)
                throw AppException.Conflict($"El practicante aún no completa las horas requeridas (validadas {validatedHours:0.##} de {current.RequiredHours:0.##}).");
            
            var now = DateTime.UtcNow;
            current.FinalEvaluation = evaluation.Trim();
            current.FinalScore = score;
            current.EvaluatedAt = now;
            current.UpdatedAt = now;
            current.StatusHistory.Add(new StatusChange
            {
                Status = current.Status,
                ChangedBy = caller.UserId,
                At = now,
                Comment = "Evaluación final registrada por la empresa"
            });
            transaction.Set(internshipRef, current);
            return current;
        });

        return InternshipDto.From(internship);
    }

    /// <summary>
    /// El administrador cierra la práctica. Requisitos: evaluación final registrada y horas validadas
    /// completas. Genera la constancia en PDF, la sube a Storage y marca la práctica como Finalizada.
    /// </summary>
    public async Task<InternshipDto> CloseAsync(Caller caller, string id)
    {
        if (caller.Role != Roles.Admin)
            throw AppException.Forbidden("Solo la coordinación puede cerrar una práctica.");

        var internshipRef = _internships.Document(id);

        // Validación rápida ANTES de generar y subir el PDF.
        var snapshot = await internshipRef.GetSnapshotAsync();
        if (!snapshot.Exists) throw AppException.NotFound("Práctica no encontrada.");
        var current = snapshot.ConvertTo<Internship>();
        var validated = await ValidatedHoursAsync(id, q => q.GetSnapshotAsync());
        EnsureReadyToClose(current, validated);

        // Datos del estudiante que aparecen en la constancia (número de cuenta).
        var studentSnap = await _usersCollection.Document(current.StudentId).GetSnapshotAsync();
        var student = studentSnap.Exists ? studentSnap.ConvertTo<User>() : null;

        // Se genera el PDF en memoria con los datos de la práctica.
        var finishedAt = DateTime.UtcNow;
        var pdf = CertificatePdfBuilder.Build(new CertificateData(
            CertificateNumber: BuildCertificateNumber(id, finishedAt),
            StudentName: current.StudentName,
            AccountNumber: student?.AccountNumber,
            Career: current.Career,
            CompanyName: current.CompanyName,
            PositionTitle: current.PositionTitle,
            ValidatedHours: validated,
            RequiredHours: current.RequiredHours,
            StartedAt: current.StartedAt,
            FinishedAt: finishedAt,
            FinalScore: current.FinalScore));

        // Storage: internships/certificates/{id}/constancia_<guid>.pdf (nombre único para no pisar archivos).
        var objectName = $"internships/certificates/{id}/constancia_{Guid.NewGuid():N}.pdf";

        try
        {
            using (var stream = new MemoryStream(pdf))
                await _storage.UploadAsync(objectName, stream, "application/pdf");

            // Transacción: se revalida todo (nadie cerró la práctica ni cambió sus horas) y se finaliza.
            var closed = await _firebase.Db.RunTransactionAsync(async transaction =>
            {
                var snap = await transaction.GetSnapshotAsync(internshipRef);
                var latest = snap.ConvertTo<Internship>();
                var hours = await ValidatedHoursAsync(id, q => transaction.GetSnapshotAsync(q));
                EnsureReadyToClose(latest, hours);

                latest.Status = InternshipStatus.Finalizada;
                latest.FinishedAt = finishedAt;
                latest.ClosedBy = caller.UserId;
                latest.CertificatePath = objectName;
                latest.UpdatedAt = finishedAt;
                latest.StatusHistory.Add(new StatusChange
                {
                    Status = InternshipStatus.Finalizada,
                    ChangedBy = caller.UserId,
                    At = finishedAt,
                    Comment = "Práctica cerrada por la coordinación; constancia emitida"
                });
                transaction.Set(internshipRef, latest);

                // El estudiante recibe el aviso en la misma transacción.
                _notifications.Stage(transaction, latest.StudentId, NotificationType.PracticaFinalizada,
                    "Su práctica fue finalizada",
                    "La coordinación cerró su práctica. Ya puede descargar su constancia de finalización.",
                    latest.ApplicationId, latest.PositionId);
                return latest;
            });

            return InternshipDto.From(closed, validated);
        }
        catch
        {
            // Si algo falló después de subir, se elimina la constancia para no dejar archivos huérfanos.
            await _storage.DeleteQuietlyAsync(new[] { objectName });
            throw;
        }
    }

    /// <summary>Descarga la constancia desde Storage (estudiante dueño, empresa de la plaza o administrador).</summary>
    public async Task<(MemoryStream Content, string ContentType, string FileName)> GetCertificateAsync(
        Caller caller, string id)
    {
        var internship = await GetOrThrowAsync(id);
        EnsureCanView(caller, internship);

        if (string.IsNullOrWhiteSpace(internship.CertificatePath))
            throw AppException.NotFound("La constancia aún no ha sido emitida: la práctica no está finalizada.");

        var (content, contentType) = await _storage.DownloadAsync(internship.CertificatePath);
        return (content, contentType, "constancia-finalizacion.pdf");
    }

    // =====================================================================
    // Utilidades
    // =====================================================================

    // Lee una práctica o lanza 404 si no existe.
    private async Task<Internship> GetOrThrowAsync(string id)
    {
        var snapshot = await _internships.Document(id).GetSnapshotAsync();
        return snapshot.Exists
            ? snapshot.ConvertTo<Internship>()
            : throw AppException.NotFound("Práctica no encontrada.");
    }

    // Suma las horas de la bitácora ya validadas. Recibe el lector para usarse dentro o fuera de una transacción.
    private async Task<double> ValidatedHoursAsync(string internshipId, Func<Query, Task<QuerySnapshot>> getQuery)
    {
        var snapshot = await getQuery(_logEntries
            .WhereEqualTo(nameof(LogEntry.InternshipId), internshipId)
            .WhereEqualTo(nameof(LogEntry.Status), LogEntryStatus.Validada));
        return snapshot.Documents.Sum(d => d.ConvertTo<LogEntry>().Hours);
    }

    // Requisitos para cerrar: práctica en curso, evaluación final registrada y horas validadas completas.
    private static void EnsureReadyToClose(Internship internship, double validatedHours)
    {
        if (internship.Status != InternshipStatus.EnCurso)
            throw AppException.Conflict("La práctica ya está finalizada.");
        if (string.IsNullOrWhiteSpace(internship.FinalEvaluation) || internship.FinalScore is null)
            throw AppException.Conflict("La empresa aún no ha registrado la evaluación final.");
        if (validatedHours < internship.RequiredHours)
            throw AppException.Conflict(
                $"Faltan horas por validar: {validatedHours:0.##} de {internship.RequiredHours:0.##} requeridas.");
    }

    // Número de constancia legible y estable: fecha de cierre + huella corta del id de la práctica.
    private static string BuildCertificateNumber(string internshipId, DateTime finishedAt)
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(internshipId)))[..8];
        return $"CONST-{finishedAt:yyyyMMdd}-{hash}";
    }

    // Control de acceso: la empresa del token debe ser la dueña de la práctica.
    private static void EnsureCompanyOwns(Caller caller, Internship internship)
    {
        if (caller.Role != Roles.Empresa || string.IsNullOrEmpty(caller.CompanyId) || caller.CompanyId != internship.CompanyId)
            throw AppException.Forbidden("Solo la empresa dueña de la plaza puede gestionar esta práctica.");
    }

    // Control de lectura: admin todo, estudiante lo suyo y empresa lo de sus plazas.
    private static void EnsureCanView(Caller caller, Internship internship)
    {
        var allowed = caller.Role switch
        {
            Roles.Admin => true,
            Roles.Estudiante => internship.StudentId == caller.UserId,
            Roles.Empresa => !string.IsNullOrEmpty(caller.CompanyId) && internship.CompanyId == caller.CompanyId,
            _ => false
        };
        if (!allowed) throw AppException.Forbidden("No tiene acceso a esta práctica.");
    }

    // Cambia el estado de una postulación y agrega al historial quién, cuándo y por qué.
    private static void ChangeApplicationStatus(Application app, string status, string changedBy, string comment)
    {
        var now = DateTime.UtcNow;
        app.Status = status;
        app.UpdatedAt = now;
        app.StatusHistory.Add(new StatusChange
        {
            Status = status,
            ChangedBy = changedBy,
            At = now,
            Comment = comment
        });
    }
}
