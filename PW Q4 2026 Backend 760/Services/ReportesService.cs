using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.Services;
public class ReportesService
{
    private readonly FirebaseService _firebase;

    public ReportesService(FirebaseService firebase)
    {
        _firebase = firebase;
    }
    private sealed class Scope
    {
        public List<Plazas> Positions { get; init; } = new();
        public List<Application> Applications { get; init; } = new();
        public List<Internship> Internships { get; init; } = new();
        /// <summary>Todas las prácticas (sin filtrar): sirve para saber si un estudiante está colocado.</summary>
        public List<Internship> AllInternships { get; init; } = new();
        public List<User> Students { get; init; } = new();
        public Dictionary<string, User> UsersById { get; init; } = new();
    }

    private async Task<Scope> LoadAsync(ReportesFiltroDto f)
    {
        var positionsTask = _firebase.GetCollection(Collections.Plazas).GetSnapshotAsync();
        var usersTask = _firebase.GetCollection(Collections.Users).GetSnapshotAsync();
        var applicationsTask = _firebase.GetCollection(Collections.Applications).GetSnapshotAsync();
        var internshipsTask = _firebase.GetCollection(Collections.Internships).GetSnapshotAsync();
        await Task.WhenAll(positionsTask, usersTask, applicationsTask, internshipsTask);

        var allPositions = positionsTask.Result.Documents.Select(d => d.ConvertTo<Plazas>()).ToList();
        var allUsers = usersTask.Result.Documents.Select(d => d.ConvertTo<User>()).ToList();
        var allApplications = applicationsTask.Result.Documents.Select(d => d.ConvertTo<Application>()).ToList();
        var allInternships = internshipsTask.Result.Documents.Select(d => d.ConvertTo<Internship>()).ToList();

        var careerId = string.IsNullOrWhiteSpace(f.Career) ? null : RequerimientosCarreraService.ToId(f.Career);
        var companyId = string.IsNullOrWhiteSpace(f.CompanyId) ? null : f.CompanyId.Trim();

        var positions = allPositions
            .Where(p => (careerId is null || RequerimientosCarreraService.ToId(p.Career) == careerId)
                        && (companyId is null || p.CompanyId == companyId))
            .ToList();
        var positionIds = positions.Select(p => p.Id).ToHashSet();

        return new Scope
        {
            Positions = positions,
            Applications = allApplications.Where(a => positionIds.Contains(a.PositionId)).ToList(),
            Internships = allInternships.Where(i => positionIds.Contains(i.PositionId)).ToList(),
            AllInternships = allInternships,
            Students = allUsers
                .Where(u => u.Role == Roles.Estudiante && u.IsActive
                            && (careerId is null || RequerimientosCarreraService.ToId(u.Career) == careerId))
                .ToList(),
            UsersById = allUsers.ToDictionary(u => u.Id)
        };
    }

    private static DateTime? PeriodStart(ReportesFiltroDto f) =>
        f.From.HasValue ? DateTime.SpecifyKind(f.From.Value.Date, DateTimeKind.Utc) : (DateTime?)null;

    private static DateTime? PeriodEnd(ReportesFiltroDto f) =>
        f.To.HasValue ? DateTime.SpecifyKind(f.To.Value.Date.AddDays(1), DateTimeKind.Utc) : (DateTime?)null;

    private static bool InRange(DateTime value, DateTime? from, DateTime? toExclusive) =>
        (from is null || value >= from) && (toExclusive is null || value < toExclusive);

    private static double Percent(int part, int total) =>
        total == 0 ? 0 : Math.Round(part * 100.0 / total, 1);

    private static double? DaysToPlacement(Internship i, Dictionary<string, Application> applicationsById)
    {
        if (!applicationsById.TryGetValue(i.ApplicationId, out var application)) return null;
        var days = (i.StartedAt - application.CreatedAt).TotalDays;
        return days < 0 ? null : Math.Round(days, 1);
    }

    public async Task<DashboardDto> GetDashboardAsync(ReportesFiltroDto f)
    {
        var s = await LoadAsync(f);
        return new DashboardDto
        {
            GeneratedAt = DateTime.UtcNow,
            Summary = BuildSummary(s, f),
            PositionsByCareer = BuildPositionsByCareer(s, f),
            PlacementByCareer = BuildPlacementByCareer(s),
            StudentsByStatus = BuildStudentsByStatus(s),
            ApplicationsByStatus = BuildApplicationsByStatus(s, f)
        };
    }

    public async Task<ReportSummaryDto> GetSummaryAsync(ReportesFiltroDto f) => BuildSummary(await LoadAsync(f), f);

    public async Task<List<CareerPositionsDto>> GetPositionsByCareerAsync(ReportesFiltroDto f) =>
        BuildPositionsByCareer(await LoadAsync(f), f);

    public async Task<List<CareerPlacementDto>> GetPlacementByCareerAsync(ReportesFiltroDto f) =>
        BuildPlacementByCareer(await LoadAsync(f));

    public async Task<List<CountItemDto>> GetStudentsByStatusAsync(ReportesFiltroDto f) =>
        BuildStudentsByStatus(await LoadAsync(f));

    public async Task<List<CountItemDto>> GetApplicationsByStatusAsync(ReportesFiltroDto f) =>
        BuildApplicationsByStatus(await LoadAsync(f), f);
    public async Task<List<PlacementRowDto>> GetPlacementsAsync(ReportesFiltroDto f)
    {
        var s = await LoadAsync(f);
        var from = PeriodStart(f);
        var to = PeriodEnd(f);

        var applicationsById = s.Applications.ToDictionary(a => a.Id);
        var positionsById = s.Positions.ToDictionary(p => p.Id);

        return s.Internships
            .Where(i => InRange(i.StartedAt, from, to))
            .OrderByDescending(i => i.StartedAt)
            .Select(i =>
            {
                positionsById.TryGetValue(i.PositionId, out var position);
                applicationsById.TryGetValue(i.ApplicationId, out var application);
                s.UsersById.TryGetValue(i.StudentId, out var student);

                return new PlacementRowDto
                {
                    InternshipId = i.Id,
                    StudentId = i.StudentId,
                    StudentName = student?.FullName ?? application?.StudentName ?? string.Empty,
                    Career = position?.Career ?? string.Empty,
                    CompanyName = position?.CompanyName ?? string.Empty,
                    PositionTitle = position?.Title ?? string.Empty,
                    Status = i.Status,
                    RequiredHours = i.RequiredHours,
                    AppliedAt = application?.CreatedAt,
                    StartedAt = i.StartedAt,
                    FinishedAt = i.FinishedAt,
                    DaysToPlacement = DaysToPlacement(i, applicationsById)
                };
            })
            .ToList();
    }
    public async Task<TrendsDto> GetTrendsAsync(ReportesFiltroDto f, string? granularity)
    {
        var g = (granularity ?? "week").Trim().ToLowerInvariant();
        if (g != "week" && g != "month")
            throw AppException.BadRequest("granularity debe ser 'week' o 'month'.");

        var s = await LoadAsync(f);

        var to = f.To.HasValue
            ? DateTime.SpecifyKind(f.To.Value.Date, DateTimeKind.Utc)
            : DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);

        DateTime from;
        if (f.From.HasValue) from = DateTime.SpecifyKind(f.From.Value.Date, DateTimeKind.Utc);
        else if (g == "week") from = to.AddDays(-7 * 11);
        else from = new DateTime(to.Year, to.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);

        if (from > to) throw AppException.BadRequest("La fecha 'from' no puede ser posterior a 'to'.");

        var points = new List<TrendPointDto>();
        for (var start = BucketStart(from, g); start <= to; start = NextBucket(start, g))
        {
            if (points.Count >= 120) throw AppException.BadRequest("El rango de fechas es demasiado grande.");
            points.Add(new TrendPointDto
            {
                PeriodStart = start,
                Period = g == "month" ? start.ToString("yyyy-MM") : start.ToString("yyyy-MM-dd")
            });
        }

        var index = points.ToDictionary(p => p.PeriodStart);
        var toExclusive = to.AddDays(1);

        void Tally(DateTime date, Action<TrendPointDto> increment)
        {
            if (!InRange(date, from, toExclusive)) return;
            if (index.TryGetValue(BucketStart(date, g), out var point)) increment(point);
        }

        foreach (var position in s.Positions.Where(pos => pos.PublishedAt.HasValue))
            Tally(position.PublishedAt!.Value, point => point.PositionsPublished++);
        foreach (var application in s.Applications)
            Tally(application.CreatedAt, point => point.Applications++);
        foreach (var internship in s.Internships)
            Tally(internship.StartedAt, point => point.Placements++);

        return new TrendsDto { Granularity = g, From = from, To = to, Points = points };
    }

    private static DateTime BucketStart(DateTime date, string granularity)
    {
        var day = DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
        if (granularity == "month") return new DateTime(day.Year, day.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var sinceMonday = ((int)day.DayOfWeek + 6) % 7; // lunes = 0 ... domingo = 6
        return day.AddDays(-sinceMonday);
    }

    private static DateTime NextBucket(DateTime start, string granularity) =>
        granularity == "month" ? start.AddMonths(1) : start.AddDays(7);

    private static ReportSummaryDto BuildSummary(Scope s, ReportesFiltroDto f)
    {
        var from = PeriodStart(f);
        var to = PeriodEnd(f);

        var positions = s.Positions.Where(p => InRange(p.CreatedAt, from, to)).ToList();
        var applications = s.Applications.Where(a => InRange(a.CreatedAt, from, to)).ToList();
        var internships = s.Internships.Where(i => InRange(i.StartedAt, from, to)).ToList();

        var published = positions.Where(p => p.PublishedAt.HasValue).ToList();
        var applicantPositionIds = applications.Select(a => a.PositionId).ToHashSet();

        var placedIds = s.AllInternships.Select(i => i.StudentId).ToHashSet();
        var enabled = s.Students.Where(u => u.IsEnabledForInternship).ToList();
        var placed = enabled.Count(u => placedIds.Contains(u.Id));

        var applicationsById = s.Applications.ToDictionary(a => a.Id);
        var days = internships
            .Select(i => DaysToPlacement(i, applicationsById))
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .ToList();

        return new ReportSummaryDto
        {
            PositionsPublished = published.Count,
            PositionsFull = published.Count(p => p.FilledSlots >= p.TotalSlots),
            PositionsWithVacancy = published.Count(p => p.FilledSlots < p.TotalSlots),
            PositionsInReview = positions.Count(p => p.Status == PlazasStatus.EnRevision),
            PositionsSuspended = positions.Count(p => p.Status == PlazasStatus.Suspendida),
            PositionsClosed = positions.Count(p => p.Status == PlazasStatus.Cerrada),
            PositionsWithoutApplicants = positions.Count(p =>
                p.Status == PlazasStatus.Publicada && !applicantPositionIds.Contains(p.Id)),
            SlotsTotal = published.Sum(p => p.TotalSlots),
            SlotsFilled = published.Sum(p => p.FilledSlots),
            SlotsVacant = published.Sum(p => Math.Max(0, p.TotalSlots - p.FilledSlots)),

            StudentsEnabled = enabled.Count,
            StudentsPlaced = placed,
            StudentsUnplaced = enabled.Count - placed,
            PlacementRate = Percent(placed, enabled.Count),

            InternshipsInProgress = internships.Count(i => i.Status == InternshipStatus.EnCurso),
            InternshipsFinished = internships.Count(i => i.Status == InternshipStatus.Finalizada),
            AveragePlacementDays = days.Count > 0 ? Math.Round(days.Average(), 1) : null,
            ApplicationsTotal = applications.Count
        };
    }

    private static List<CareerPositionsDto> BuildPositionsByCareer(Scope s, ReportesFiltroDto f)
    {
        var from = PeriodStart(f);
        var to = PeriodEnd(f);

        return s.Positions
            .Where(p => InRange(p.CreatedAt, from, to))
            .GroupBy(p => RequerimientosCarreraService.ToId(p.Career))
            .Select(g =>
            {
                var published = g.Where(p => p.PublishedAt.HasValue).ToList();
                return new CareerPositionsDto
                {
                    Career = g.First().Career,
                    PositionsTotal = g.Count(),
                    PositionsPublished = published.Count,
                    SlotsTotal = published.Sum(p => p.TotalSlots),
                    SlotsFilled = published.Sum(p => p.FilledSlots),
                    SlotsVacant = published.Sum(p => Math.Max(0, p.TotalSlots - p.FilledSlots))
                };
            })
            .OrderBy(c => c.Career)
            .ToList();
    }

    private static List<CareerPlacementDto> BuildPlacementByCareer(Scope s)
    {
        var placedIds = s.AllInternships.Select(i => i.StudentId).ToHashSet();

        return s.Students
            .Where(u => u.IsEnabledForInternship && !string.IsNullOrWhiteSpace(u.Career))
            .GroupBy(u => RequerimientosCarreraService.ToId(u.Career))
            .Select(g =>
            {
                var placed = g.Count(u => placedIds.Contains(u.Id));
                return new CareerPlacementDto
                {
                    Career = g.First().Career!,
                    Enabled = g.Count(),
                    Placed = placed,
                    Unplaced = g.Count() - placed,
                    PlacementRate = Percent(placed, g.Count())
                };
            })
            .OrderBy(c => c.Career)
            .ToList();
    }

    private static List<CountItemDto> BuildStudentsByStatus(Scope s)
    {
        var internshipsByStudent = s.AllInternships
            .GroupBy(i => i.StudentId)
            .ToDictionary(g => g.Key, g => g.ToList());

        int notEnabled = 0, unplaced = 0, inProgress = 0, finished = 0;

        foreach (var student in s.Students)
        {
            if (internshipsByStudent.TryGetValue(student.Id, out var internships))
            {
                if (internships.Any(i => i.Status == InternshipStatus.EnCurso)) inProgress++;
                else finished++;
            }
            else if (student.IsEnabledForInternship) unplaced++;
            else notEnabled++;
        }

        return
        [
            new CountItemDto { Key = "NoHabilitados", Label = "No habilitados", Count = notEnabled },
            new CountItemDto { Key = "HabilitadosSinColocar", Label = "Habilitados sin colocar", Count = unplaced },
            new CountItemDto { Key = "EnPractica", Label = "En práctica", Count = inProgress },
            new CountItemDto { Key = "Finalizada", Label = "Práctica finalizada", Count = finished }
        ];
    }

    private static List<CountItemDto> BuildApplicationsByStatus(Scope s, ReportesFiltroDto f)
    {
        var from = PeriodStart(f);
        var to = PeriodEnd(f);

        var counts = s.Applications
            .Where(a => InRange(a.CreatedAt, from, to))
            .GroupBy(a => a.Status)
            .ToDictionary(g => g.Key, g => g.Count());

        string[] statuses =
        [
            ApplicationStatus.Enviada, ApplicationStatus.Preseleccionada, ApplicationStatus.Entrevista,
            ApplicationStatus.Seleccionada, ApplicationStatus.Aceptada, ApplicationStatus.Rechazada,
            ApplicationStatus.Declinada, ApplicationStatus.Cancelada
        ];

        return statuses
            .Select(status => new CountItemDto
            {
                Key = status,
                Label = status,
                Count = counts.GetValueOrDefault(status)
            })
            .ToList();
    }
}
