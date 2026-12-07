using System.ComponentModel.DataAnnotations;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.DTOs;

public class PlazasInputDto
{
    [Required(ErrorMessage = "El puesto de la plaza es obligatorio")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "El puesto debe tener entre 3 y 100 caracteres.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "La carrera requerida es obligatoria.")]
    public string Career { get; set; } = string.Empty;

    [Range(1, 100, ErrorMessage = "Los cupos deben estar entre 1 y 100. No menor a eso")]
    public int TotalSlots { get; set; }

    [Required(ErrorMessage = "La modalidad es obligatoria de la plaza es obligatoria")]
    [AllowedValues(PositionModality.Presencial, PositionModality.Remota, PositionModality.Hibrida,
        ErrorMessage = "La modalidad debe ser Presencial, Remota o Hibrida. Otras no son permitidas")]
    public string Modality { get; set; } = string.Empty;

    [Required(ErrorMessage = "La ubicación es obligatoria.")]
    public string Location { get; set; } = string.Empty;

    [Required(ErrorMessage = "El horario es obligatorio.")]
    public string Schedule { get; set; } = string.Empty;

    [Required(ErrorMessage = "La duración es obligatoria.")]
    public string Duration { get; set; } = string.Empty;

    [Required(ErrorMessage = "Las funciones son obligatorias.")]
    public string Functions { get; set; } = string.Empty;
}
    public class StatusCommentDto
{
    [StringLength(500)]
    public string? Comment { get; set; }
}
    public class PlazasFiltroDto
{
    public string? Career { get; set; }
    public string? Modalidad { get; set; }
    
    public string? Location { get; set; }
  
    public string? Status { get; set; }
 
    public string? CompanyId { get; set; }
  
    public bool? WithoutApplicants { get; set; }
    public bool? Full { get; set; }
}
    public class PlazasDto
{
    public string Id { get; set; } = string.Empty;
    public string CompanyId { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Career { get; set; } = string.Empty;
    public int TotalSlots { get; set; }
    public int FilledSlots { get; set; }
    public int AvailableSlots { get; set; }
    public bool IsFull { get; set; }
    public string Modality { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Schedule { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string Functions { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    /// <summary>Postulaciones recibidas. Null para estudiantes.</summary>
    public int? ApplicationsCount { get; set; }
    public List<StatusChange> StatusHistory { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }

    public static PlazasDto From(Plazas p, int? applicationsCount = null) => new()
    {
        Id = p.Id,
        CompanyId = p.CompanyId,
        CompanyName = p.CompanyName,
        Title = p.Title,
        Career = p.Career,
        TotalSlots = p.TotalSlots,
        FilledSlots = p.FilledSlots,
        AvailableSlots = Math.Max(0, p.TotalSlots - p.FilledSlots),
        IsFull = p.FilledSlots >= p.TotalSlots,
        Modality = p.Modality,
        Location = p.Location,
        Schedule = p.Schedule,
        Duration = p.Duration,
        Functions = p.Functions,
        Status = p.Status,
        ApplicationsCount = applicationsCount,
        StatusHistory = p.StatusHistory,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt,
        PublishedAt = p.PublishedAt
    };
}



