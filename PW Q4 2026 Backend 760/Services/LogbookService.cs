using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.Services;

/// <summary>
/// Bitácora de la práctica: registro de horas, validación/rechazo por el responsable de la empresa,
/// inmutabilidad de las horas validadas, progreso y evaluación final.
/// Las operaciones que cambian estado usan transacciones de Firestore para que
/// una hora validada nunca pueda modificarse por una escritura concurrente.
/// </summary>
public class LogbookService
{
    private const double MaxHoursPerDay = 24;

    private readonly FirestoreDb _db;
    private readonly CollectionReference _entries;
    private readonly CollectionReference _internships;
    private readonly CollectionReference _companies;

    public LogbookService(FirebaseService firebase)
    {
        _db = firebase.Db;
        _entries = firebase.GetCollection(Collections.LogEntries);
        _internships = firebase.GetCollection(Collections.Internships);
        _companies = firebase.GetCollection(Collections.Companies);
    }

    // ------------------------------------------------------------------
    // Estudiante: registrar y corregir horas
    // ------------------------------------------------------------------

    public async Task<LogEntry> CreateAsync(string internshipId, string studentId, CreateLogEntryDto dto)
    {
        var date = ToUtcDate(dto.Date);
        if (date > DateTime.UtcNow.Date)
            throw AppException.BadRequest("No se pueden registrar horas con fecha futura.");

        var internshipRef = _internships.Document(internshipId);
        var entryRef = _entries.Document();

        var entry = await _db.RunTransactionAsync(async tx =>
        {
            var internshipSnap = await tx.GetSnapshotAsync(internshipRef);
            if (!internshipSnap.Exists) throw AppException.NotFound("Práctica no encontrada.");
            var internship = internshipSnap.ConvertTo<Internship>();

            if (internship.StudentId != studentId)
                throw AppException.Forbidden("Solo el practicante puede registrar horas en su bitácora.");
            if (internship.Status != InternshipStatus.EnCurso)
                throw AppException.Conflict("La práctica no está en curso: no se pueden registrar más horas.");

            var existingSnap = await tx.GetSnapshotAsync(_entries.WhereEqualTo(nameof(LogEntry.InternshipId), internshipId));
            var existing = existingSnap.Documents.Select(d => d.ConvertTo<LogEntry>()).ToList();

            var sameDay = existing
                .Where(e => e.Status != LogEntryStatus.Rechazada && e.Date.ToUniversalTime().Date == date)
                .Sum(e => e.Hours);
            if (sameDay + dto.Hours > MaxHoursPerDay)
                throw AppException.BadRequest($"No se pueden registrar más de {MaxHoursPerDay} horas en un mismo día (ya hay {sameDay} h ese día).");

            var registered = existing.Where(e => e.Status != LogEntryStatus.Rechazada).Sum(e => e.Hours);
            if (registered + dto.Hours > internship.RequiredHours)
                throw AppException.BadRequest(
                    $"Excede las horas requeridas: ya tiene {registered} h registradas de {internship.RequiredHours} h.");

            var created = new LogEntry
            {
                InternshipId = internshipId,
                StudentId = studentId,
                CompanyId = internship.CompanyId,
                Date = date,
                Hours = dto.Hours,
                Description = dto.Description.Trim(),
                Status = LogEntryStatus.Pendiente,
                CreatedAt = DateTime.UtcNow
            };
            tx.Create(entryRef, created);
            return created;
        });

        entry.Id = entryRef.Id;
        return entry;
    }

    /// <summary>
    /// El estudiante corrige una entrada propia. Solo si está Pendiente o Rechazada;
    /// una Validada es inmutable. Al corregir una rechazada vuelve a Pendiente para nueva revisión.
    /// </summary>
    public async Task<LogEntry> UpdateAsync(string entryId, string studentId, CreateLogEntryDto dto)
    {
        var date = ToUtcDate(dto.Date);
        if (date > DateTime.UtcNow.Date)
            throw AppException.BadRequest("No se pueden registrar horas con fecha futura.");

        var entryRef = _entries.Document(entryId);

        return await _db.RunTransactionAsync(async tx =>
        {
            var snap = await tx.GetSnapshotAsync(entryRef);
            if (!snap.Exists) throw AppException.NotFound("Entrada de bitácora no encontrada.");
            var entry = snap.ConvertTo<LogEntry>();

            if (entry.StudentId != studentId)
                throw AppException.Forbidden("Solo puede modificar sus propias entradas.");
            if (entry.Status == LogEntryStatus.Validada)
                throw AppException.Conflict("Una hora ya validada no puede modificarse.");

            var internshipSnap = await tx.GetSnapshotAsync(_internships.Document(entry.InternshipId));
            if (!internshipSnap.Exists) throw AppException.NotFound("Práctica no encontrada.");
            var internship = internshipSnap.ConvertTo<Internship>();
            if (internship.Status != InternshipStatus.EnCurso)
                throw AppException.Conflict("La práctica no está en curso.");

            var allSnap = await tx.GetSnapshotAsync(_entries.WhereEqualTo(nameof(LogEntry.InternshipId), entry.InternshipId));
            var others = allSnap.Documents
                .Select(d => d.ConvertTo<LogEntry>())
                .Where(e => e.Id != entryId && e.Status != LogEntryStatus.Rechazada)
                .ToList();

            var sameDay = others.Where(e => e.Date.ToUniversalTime().Date == date).Sum(e => e.Hours);
            if (sameDay + dto.Hours > MaxHoursPerDay)
                throw AppException.BadRequest($"No se pueden registrar más de {MaxHoursPerDay} horas en un mismo día.");

            var registeredOthers = others.Sum(e => e.Hours);
            if (registeredOthers + dto.Hours > internship.RequiredHours)
                throw AppException.BadRequest("Excede las horas requeridas de la práctica.");

            tx.Update(entryRef, new Dictionary<string, object>
            {
                [nameof(LogEntry.Date)] = date,
                [nameof(LogEntry.Hours)] = dto.Hours,
                [nameof(LogEntry.Description)] = dto.Description.Trim(),
                [nameof(LogEntry.Status)] = LogEntryStatus.Pendiente,
                [nameof(LogEntry.ReviewedBy)] = null!,
                [nameof(LogEntry.ReviewedAt)] = null!,
                [nameof(LogEntry.ReviewComment)] = null!
            });

            entry.Date = date;
            entry.Hours = dto.Hours;
            entry.Description = dto.Description.Trim();
            entry.Status = LogEntryStatus.Pendiente;
            entry.ReviewedBy = null;
            entry.ReviewedAt = null;
            entry.ReviewComment = null;
            return entry;
        });
    }

    // ------------------------------------------------------------------
    // Empresa: validar / rechazar horas
    // ------------------------------------------------------------------

    public Task<LogEntry> ValidateAsync(string entryId, string reviewerId, string? comment) =>
        ReviewAsync(entryId, reviewerId, LogEntryStatus.Validada, comment);

    public Task<LogEntry> RejectAsync(string entryId, string reviewerId, string comment) =>
        ReviewAsync(entryId, reviewerId, LogEntryStatus.Rechazada, comment);

    private async Task<LogEntry> ReviewAsync(string entryId, string reviewerId, string newStatus, string? comment)
    {
        var entryRef = _entries.Document(entryId);

        return await _db.RunTransactionAsync(async tx =>
        {
            // Todas las lecturas primero (requisito de las transacciones de Firestore).
            var snap = await tx.GetSnapshotAsync(entryRef);
            if (!snap.Exists) throw AppException.NotFound("Entrada de bitácora no encontrada.");
            var entry = snap.ConvertTo<LogEntry>();

            var companySnap = await tx.GetSnapshotAsync(_companies.Document(entry.CompanyId));
            if (!companySnap.Exists) throw AppException.NotFound("Empresa no encontrada.");
            var company = companySnap.ConvertTo<Company>();

            // Solo el responsable de la empresa de la plaza puede validar.
            if (company.OwnerUserId != reviewerId)
                throw AppException.Forbidden("Solo el responsable de la empresa de esta práctica puede validar o rechazar horas.");

            if (entry.Status == LogEntryStatus.Validada)
                throw AppException.Conflict("Una hora ya validada es inmutable y no puede modificarse.");
            if (entry.Status != LogEntryStatus.Pendiente)
                throw AppException.Conflict("Esta entrada ya fue rechazada; el estudiante debe corregirla para volver a revisarla.");

            var now = DateTime.UtcNow;
            var cleanComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();

            tx.Update(entryRef, new Dictionary<string, object>
            {
                [nameof(LogEntry.Status)] = newStatus,
                [nameof(LogEntry.ReviewedBy)] = reviewerId,
                [nameof(LogEntry.ReviewedAt)] = now,
                [nameof(LogEntry.ReviewComment)] = cleanComment!
            });

            entry.Status = newStatus;
            entry.ReviewedBy = reviewerId;
            entry.ReviewedAt = now;
            entry.ReviewComment = cleanComment;
            return entry;
        });
    }

    // ------------------------------------------------------------------
    // Consultas y progreso
    // ------------------------------------------------------------------

    public async Task<List<LogEntry>> ListAsync(string internshipId, string userId, string role, string? status)
    {
        var internship = await GetInternshipOrThrowAsync(internshipId);
        await EnsureCanViewAsync(internship, userId, role);

        var list = await GetEntriesAsync(internshipId);
        if (!string.IsNullOrWhiteSpace(status))
            list = list.Where(e => string.Equals(e.Status, status, StringComparison.OrdinalIgnoreCase)).ToList();

        return list.OrderByDescending(e => e.Date).ThenByDescending(e => e.CreatedAt).ToList();
    }

    public async Task<HoursProgressDto> GetProgressAsync(string internshipId, string userId, string role)
    {
        var internship = await GetInternshipOrThrowAsync(internshipId);
        await EnsureCanViewAsync(internship, userId, role);

        var entries = await GetEntriesAsync(internshipId);
        return BuildProgress(internship, entries);
    }

    // ------------------------------------------------------------------
    // Empresa: evaluación final
    // ------------------------------------------------------------------

    public async Task<Internship> SetFinalEvaluationAsync(string internshipId, string reviewerId, FinalEvaluationDto dto)
    {
        var internshipRef = _internships.Document(internshipId);

        return await _db.RunTransactionAsync(async tx =>
        {
            var internshipSnap = await tx.GetSnapshotAsync(internshipRef);
            if (!internshipSnap.Exists) throw AppException.NotFound("Práctica no encontrada.");
            var internship = internshipSnap.ConvertTo<Internship>();

            var companySnap = await tx.GetSnapshotAsync(_companies.Document(internship.CompanyId));
            if (!companySnap.Exists) throw AppException.NotFound("Empresa no encontrada.");
            if (companySnap.ConvertTo<Company>().OwnerUserId != reviewerId)
                throw AppException.Forbidden("Solo el responsable de la empresa puede registrar la evaluación final.");

            if (internship.Status != InternshipStatus.EnCurso)
                throw AppException.Conflict("La práctica ya no está en curso.");
            if (internship.FinalEvaluation is not null)
                throw AppException.Conflict("La evaluación final ya fue registrada.");

            var entriesSnap = await tx.GetSnapshotAsync(_entries.WhereEqualTo(nameof(LogEntry.InternshipId), internshipId));
            var validated = entriesSnap.Documents
                .Select(d => d.ConvertTo<LogEntry>())
                .Where(e => e.Status == LogEntryStatus.Validada)
                .Sum(e => e.Hours);

            if (validated < internship.RequiredHours)
                throw AppException.Conflict(
                    $"El practicante aún no completa las horas requeridas (validadas {validated} de {internship.RequiredHours}).");

            var now = DateTime.UtcNow;
            var evaluation = dto.Evaluation.Trim();
            internship.StatusHistory.Add(new StatusChange
            {
                Status = "EvaluacionRegistrada",
                ChangedBy = reviewerId,
                At = now,
                Comment = "Evaluación final registrada por la empresa."
            });

            tx.Update(internshipRef, new Dictionary<string, object>
            {
                [nameof(Internship.FinalEvaluation)] = evaluation,
                [nameof(Internship.FinalScore)] = dto.Score,
                [nameof(Internship.StatusHistory)] = internship.StatusHistory,
                [nameof(Internship.UpdatedAt)] = now
            });

            internship.FinalEvaluation = evaluation;
            internship.FinalScore = dto.Score;
            internship.UpdatedAt = now;
            return internship;
        });
    }

    // ------------------------------------------------------------------
    // Auxiliares
    // ------------------------------------------------------------------

    private static HoursProgressDto BuildProgress(Internship internship, List<LogEntry> entries)
    {
        var validated = entries.Where(e => e.Status == LogEntryStatus.Validada).Sum(e => e.Hours);
        var pending = entries.Where(e => e.Status == LogEntryStatus.Pendiente).Sum(e => e.Hours);
        var rejected = entries.Where(e => e.Status == LogEntryStatus.Rechazada).Sum(e => e.Hours);
        var required = internship.RequiredHours;

        return new HoursProgressDto
        {
            InternshipId = internship.Id,
            RequiredHours = required,
            RegisteredHours = validated + pending,
            ValidatedHours = validated,
            PendingHours = pending,
            RejectedHours = rejected,
            RemainingHours = Math.Max(0, required - validated),
            PercentValidated = required > 0 ? Math.Round(Math.Min(100, validated / required * 100), 2) : 0,
            RequiredHoursCompleted = required > 0 && validated >= required,
            HasFinalEvaluation = internship.FinalEvaluation is not null
        };
    }

    private async Task<List<LogEntry>> GetEntriesAsync(string internshipId)
    {
        var snap = await _entries.WhereEqualTo(nameof(LogEntry.InternshipId), internshipId).GetSnapshotAsync();
        return snap.Documents.Select(d => d.ConvertTo<LogEntry>()).ToList();
    }

    private async Task<Internship> GetInternshipOrThrowAsync(string internshipId)
    {
        var snap = await _internships.Document(internshipId).GetSnapshotAsync();
        return snap.Exists ? snap.ConvertTo<Internship>() : throw AppException.NotFound("Práctica no encontrada.");
    }

    /// <summary>Estudiante: solo la suya. Empresa: solo prácticas de su empresa (responsable). Admin: todas.</summary>
    private async Task EnsureCanViewAsync(Internship internship, string userId, string role)
    {
        switch (role)
        {
            case Roles.Admin:
                return;
            case Roles.Estudiante when internship.StudentId == userId:
                return;
            case Roles.Empresa:
                var companySnap = await _companies.Document(internship.CompanyId).GetSnapshotAsync();
                if (companySnap.Exists && companySnap.ConvertTo<Company>().OwnerUserId == userId)
                    return;
                break;
        }

        throw AppException.Forbidden("No tiene acceso a la bitácora de esta práctica.");
    }

    /// <summary>Firestore exige DateTime con Kind=Utc; se guarda la fecha sin hora.</summary>
    private static DateTime ToUtcDate(DateTime value) =>
        DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
}
