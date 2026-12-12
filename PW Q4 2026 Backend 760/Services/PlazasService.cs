using System.Globalization;
using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Models;


namespace PW_Q4_2026_Backend_760.Services;


public class PlazasService
{
    private readonly FirebaseService _firebase;
    private readonly CompaniesService _companies;
    private readonly RequerimientosCarreraService _careers;
    private readonly UserService _users;

    private readonly CollectionReference _plazas;
    private readonly CollectionReference _applications;
    private readonly CollectionReference _internships;

    public PlazasService(FirebaseService firebase, CompaniesService companies,
        RequerimientosCarreraService careers, UserService users)
    {
        _firebase = firebase;
        _companies = companies;
        _careers = careers;
        _users = users;

        _plazas = firebase.GetCollection(Collections.Plazas);
        _applications = firebase.GetCollection(Collections.Applications);
        _internships = firebase.GetCollection(Collections.Internships);
    }

    public async Task<Plazas> CreateAsync(Caller caller, PlazasInputDto dto)
    {
        var companyId = caller.CompanyId
                        ?? throw AppException.Forbidden("Su cuenta no está asociada a una empresa todavia.");

        var company = await _companies.GetOrThrowAsync(companyId);
        if (!company.IsActive)
            throw AppException.Forbidden("Esta empresa esta desactivada.");
        if (company.Status != CompanyStatus.Aprobada)
            throw AppException.Forbidden("La administracion debe aprobar el registro de la empresa antes de poder registrar alguna plaza.");

        var career = await _careers.RequireAsync(dto.Career);

        var docRef = _plazas.Document();
        var now = DateTime.UtcNow;
        var plazas = new Plazas
        {
            Id = docRef.Id,
            CompanyId = company.Id,
            CompanyName = company.Name,
            Title = dto.Title.Trim(),
            Career = career.Career,
            TotalSlots = dto.TotalSlots,
            FilledSlots = 0,
            Modality = dto.Modality,
            Location = dto.Location.Trim(),
            Schedule = dto.Schedule.Trim(),
            Duration = dto.Duration.Trim(),
            Functions = dto.Functions.Trim(),
            Status = PlazasStatus.EnRevision,
            CreatedAt = now,
            UpdatedAt = now
        };
        plazas.StatusHistory.Add(new StatusChange
        {
            Status = PlazasStatus.EnRevision,
            ChangedBy = caller.UserId,
            At = now,
            Comment = "Plaza enviada para revision"
        });

        await docRef.SetAsync(plazas);
        return plazas;
    }

    public async Task<Plazas> UpdateAsync(Caller caller, string id, PlazasInputDto dto)
    {
        var career = await _careers.RequireAsync(dto.Career);

        return await MutateAsync(id, (p, activeInternships) =>
        {
            EnsureCanManage(caller, p);

            if (p.Status == PlazasStatus.Cerrada)
                throw AppException.Conflict("No se puede editar una plaza ya cerrada.");
            if (activeInternships > 0)
                throw AppException.Conflict("No se puede editar una plaza que tiene practicantes en curso.");
            if (dto.TotalSlots < p.FilledSlots)
                throw AppException.BadRequest($"Los cupos no pueden ser menos que los ya ocupados ({p.FilledSlots}).");

            p.Title = dto.Title.Trim();
            p.Career = career.Career;
            p.TotalSlots = dto.TotalSlots;
            p.Modality = dto.Modality;
            p.Location = dto.Location.Trim();
            p.Schedule = dto.Schedule.Trim();
            p.Duration = dto.Duration.Trim();
            p.Functions = dto.Functions.Trim();
            p.UpdatedAt = DateTime.UtcNow;
        });
    }
    public async Task<Plazas> PublicarAsync(string adminId, string id)
    {
        var current = await GetOrThrowAsync(id);
        var company = await _companies.GetOrThrowAsync(current.CompanyId);
        if (company.Status != CompanyStatus.Aprobada || !company.IsActive)
            throw AppException.Conflict("No ha sido publicado. La empresa correspondiente no existe o ha sido desactivada.");

        return await MutateAsync(id, (p, _) =>
        {
            if (p.Status is not (PlazasStatus.EnRevision or PlazasStatus.Suspendida))
                throw AppException.Conflict($"Solo se puede publicar una plaza en revisión o suspendida (estado actual: {p.Status}).");
            if (p.FilledSlots >= p.TotalSlots)
                throw AppException.Conflict("La plaza no tiene cupos disponibles.");

            ApplyStatus(p, PlazasStatus.Publicada, adminId, "Plaza publicada");
        });
    }
    public Task<Plazas> SuspenderAsync(string adminId, string id, string? comment) =>
        MutateAsync(id, (p, _) =>
        {
            if (p.Status != PlazasStatus.Publicada)
                throw AppException.Conflict("Solo podra suspender una plaza que exista.");

            ApplyStatus(p, PlazasStatus.Suspendida, adminId, comment ?? "Plaza suspendida correctamente");
        });

    public Task<Plazas> CloseAsync(Caller caller, string id, string? comment) =>
        MutateAsync(id, (p, activeInternships) =>
        {
            EnsureCanManage(caller, p);

            if (p.Status == PlazasStatus.Cerrada)
                throw AppException.Conflict("La plaza ya está cerrada.");
            if (caller.Role == Roles.Empresa && activeInternships > 0)
                throw AppException.Conflict("No se puede cerrar una plaza que ya tiene practicantes.");

            ApplyStatus(p, PlazasStatus.Cerrada, caller.UserId, comment ?? "Plaza cerrada");
        });

    public async Task SuspendPublishedByCompanyAsync(string companyId, string adminId, string comment)
    {
        var snapshot = await _plazas
            .WhereEqualTo(nameof(Plazas.CompanyId), companyId)
            .WhereEqualTo(nameof(Plazas.Status), PlazasStatus.Publicada)
            .GetSnapshotAsync();

        foreach (var doc in snapshot.Documents)
            await SuspenderAsync(adminId, doc.Id, comment);
    }

    public async Task<Plazas> GetOrThrowAsync(string id)
    {
        var snapshot = await _plazas.Document(id).GetSnapshotAsync();
        return snapshot.Exists ? snapshot.ConvertTo<Plazas>() : throw AppException.NotFound("Plaza no encontrada.");
    }

    public async Task<PlazasDto> GetAsync(Caller caller, string id)
    {
        var position = await GetOrThrowAsync(id);

        switch (caller.Role)
        {
            case Roles.Admin:
            case Roles.Empresa:
                if (caller.Role == Roles.Empresa && position.CompanyId != caller.CompanyId)
                    throw AppException.Forbidden("No tiene acceso a esta plaza.");

                var count = (await _applications
                    .WhereEqualTo(nameof(Application.PositionId), id)
                    .GetSnapshotAsync()).Count;
                return PlazasDto.From(position, count);

            case Roles.Estudiante:
                if (position.Status != PlazasStatus.Publicada)
                    throw AppException.NotFound("Plaza no encontrada.");
                return PlazasDto.From(position);

            default:
                throw AppException.Forbidden("No tiene acceso a esta plaza.");
        }
    }
    public async Task<List<PlazasDto>> ListAsync(Caller caller, PlazasFiltroDto f)
    {
        Query query = _plazas;
        var career = Clean(f.Career);
        var status = Clean(f.Status);
        string? companyScope = null;

        switch (caller.Role)
        {
            case Roles.Empresa:
                companyScope = caller.CompanyId
                               ?? throw AppException.Forbidden("Su cuenta no está asociada a una empresa.");
                query = query.WhereEqualTo(nameof(Plazas.CompanyId), companyScope);
                if (status is not null) query = query.WhereEqualTo(nameof(Plazas.Status), status);
                break;

            case Roles.Estudiante:
                query = query.WhereEqualTo(nameof(Plazas.Status), PlazasStatus.Publicada);
                career ??= Clean((await _users.GetOrThrowAsync(caller.UserId)).Career);
                break;

            case Roles.Admin:
                companyScope = Clean(f.CompanyId);
                if (companyScope is not null) query = query.WhereEqualTo(nameof(Plazas.CompanyId), companyScope);
                if (status is not null) query = query.WhereEqualTo(nameof(Plazas.Status), status);
                break;

            default:
                throw AppException.Forbidden("No tiene acceso a las plazas.");
        }

        var snapshot = await query.GetSnapshotAsync();
        IEnumerable<Plazas> list = snapshot.Documents.Select(d => d.ConvertTo<Plazas>());

        if (career is not null)
        {
            var careerId = RequerimientosCarreraService.ToId(career);
            list = list.Where(p => RequerimientosCarreraService.ToId(p.Career) == careerId);
        }
        if (Clean(f.Modalidad) is { } modality)
            list = list.Where(p => string.Equals(p.Modality, modality, StringComparison.OrdinalIgnoreCase));
        if (Clean(f.Location) is { } location)
            list = list.Where(p => Contains(p.Location, location));
        if (f.Full is bool full)
            list = list.Where(p => (p.FilledSlots >= p.TotalSlots) == full);
        if (caller.Role == Roles.Estudiante)
            list = list.Where(p => p.FilledSlots < p.TotalSlots);

        Dictionary<string, int>? counts = null;
        if (caller.Role != Roles.Estudiante)
        {
            counts = await CountApplicationsAsync(companyScope);
            if (f.WithoutApplicants is bool without)
                list = list.Where(p => (counts.GetValueOrDefault(p.Id) == 0) == without);
        }

        return list
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => PlazasDto.From(p, counts is null ? null : counts.GetValueOrDefault(p.Id)))
            .ToList();
    }
    private async Task<Dictionary<string, int>> CountApplicationsAsync(string? companyId)
    {
        Query query = _applications;
        if (companyId is not null) query = query.WhereEqualTo(nameof(Application.CompanyId), companyId);

        var snapshot = await query.GetSnapshotAsync();
        return snapshot.Documents
            .Select(d => d.GetValue<string>(nameof(Application.PositionId)))
            .GroupBy(positionId => positionId)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    private async Task<Plazas> MutateAsync(string id, Action<Plazas, int> mutate)
    {
        var docRef = _plazas.Document(id);
        var activeInternshipsQuery = _internships
            .WhereEqualTo(nameof(Internship.PositionId), id)
            .WhereEqualTo(nameof(Internship.Status), InternshipStatus.EnCurso);

        return await _firebase.Db.RunTransactionAsync(async transaction =>
        {
            var snapshot = await transaction.GetSnapshotAsync(docRef);
            if (!snapshot.Exists) throw AppException.NotFound("Plaza no encontrada.");

            var position = snapshot.ConvertTo<Plazas>();
            var activeInternships = (await transaction.GetSnapshotAsync(activeInternshipsQuery)).Count;

            mutate(position, activeInternships);

            transaction.Set(docRef, position);
            return position;
        });
    }

    private static void EnsureCanManage(Caller caller, Plazas position)
    {
        if (caller.Role == Roles.Admin) return;
        if (caller.Role == Roles.Empresa && caller.CompanyId == position.CompanyId) return;
        throw AppException.Forbidden("No tiene permisos para modificar esta plaza.");
    }
    private static void ApplyStatus(Plazas p, string status, string changedBy, string? comment)
    {
        var now = DateTime.UtcNow;
        p.Status = status;
        p.UpdatedAt = now;
        if (status == PlazasStatus.Publicada && p.PublishedAt is null) p.PublishedAt = now;

        p.StatusHistory.Add(new StatusChange
        {
            Status = status,
            ChangedBy = changedBy,
            At = now,
            Comment = comment
        });
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool Contains(string text, string search) =>
        CultureInfo.InvariantCulture.CompareInfo.IndexOf(
            text, search, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
