namespace PW_Q4_2026_Backend_760.DTOs;

public class ReportesFiltroDto
{
    public string? Career { get; set; }
    public string? CompanyId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}
    public class ReportSummaryDto
{
    public int PositionsPublished { get; set; }
    public int PositionsFull { get; set; }
    public int PositionsWithVacancy { get; set; }
    public int PositionsInReview { get; set; }
    public int PositionsSuspended { get; set; }
    public int PositionsClosed { get; set; }
    public int PositionsWithoutApplicants { get; set; }
    public int SlotsTotal { get; set; }
    public int SlotsFilled { get; set; }
    public int SlotsVacant { get; set; }
    public int StudentsEnabled { get; set; }
    public int StudentsPlaced { get; set; }
    public int StudentsUnplaced { get; set; }
    public double PlacementRate { get; set; }
    public int InternshipsInProgress { get; set; }
    public int InternshipsFinished { get; set; }
    public double? AveragePlacementDays { get; set; }
    public int ApplicationsTotal { get; set; }
}
    public class CareerPositionsDto
{
    public string Career { get; set; } = string.Empty;
    public int PositionsTotal { get; set; }
    public int PositionsPublished { get; set; }
    public int SlotsTotal { get; set; }
    public int SlotsFilled { get; set; }
    public int SlotsVacant { get; set; }
}
    public class CareerPlacementDto
{
    public string Career { get; set; } = string.Empty;
    public int Enabled { get; set; }
    public int Placed { get; set; }
    public int Unplaced { get; set; }
    public double PlacementRate { get; set; }
}
public class CountItemDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}
public class TrendPointDto
{
    public string Period { get; set; } = string.Empty;
    public DateTime PeriodStart { get; set; }
    public int PositionsPublished { get; set; }
    public int Applications { get; set; }
    public int Placements { get; set; }
}
    public class TrendsDto
{
    public string Granularity { get; set; } = string.Empty;
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public List<TrendPointDto> Points { get; set; } = new();
}

    public class PlacementRowDto
{
    public string InternshipId { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string Career { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string PositionTitle { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public double RequiredHours { get; set; }
    public DateTime? AppliedAt { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public double? DaysToPlacement { get; set; }
}
    public class DashboardDto
{
    public DateTime GeneratedAt { get; set; }
    public ReportSummaryDto Summary { get; set; } = new();
    public List<CareerPositionsDto> PositionsByCareer { get; set; } = new();
    public List<CareerPlacementDto> PlacementByCareer { get; set; } = new();
    public List<CountItemDto> StudentsByStatus { get; set; } = new();
    public List<CountItemDto> ApplicationsByStatus { get; set; } = new();
}


