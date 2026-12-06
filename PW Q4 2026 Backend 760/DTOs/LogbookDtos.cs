using System.ComponentModel.DataAnnotations;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.DTOs;

/// <summary>Datos para registrar (o corregir) una actividad de la bitácora.</summary>
public class CreateLogEntryDto
{
    [Required(ErrorMessage = "La fecha es obligatoria.")]
    public DateTime Date { get; set; }

    [Range(0.25, 24, ErrorMessage = "Las horas deben estar entre 0.25 y 24.")]
    public double Hours { get; set; }

    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "La descripción debe tener entre 5 y 1000 caracteres.")]
    public string Description { get; set; } = string.Empty;
}

/// <summary>Validación de horas por la empresa (comentario opcional).</summary>
public class ValidateLogEntryDto
{
    [StringLength(500)]
    public string? Comment { get; set; }
}

/// <summary>Rechazo de horas por la empresa (comentario obligatorio).</summary>
public class RejectLogEntryDto
{
    [Required(ErrorMessage = "El comentario es obligatorio al rechazar horas.")]
    [StringLength(500, MinimumLength = 3, ErrorMessage = "El comentario debe tener entre 3 y 500 caracteres.")]
    public string Comment { get; set; } = string.Empty;
}

/// <summary>Evaluación final del practicante, registrada por la empresa.</summary>
public class FinalEvaluationDto
{
    [Required(ErrorMessage = "La evaluación es obligatoria.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "La evaluación debe tener entre 10 y 2000 caracteres.")]
    public string Evaluation { get; set; } = string.Empty;

    [Range(0, 100, ErrorMessage = "La calificación debe estar entre 0 y 100.")]
    public double Score { get; set; }
}

public class LogEntryDto
{
    public string Id { get; set; } = string.Empty;
    public string InternshipId { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string CompanyId { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public double Hours { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewComment { get; set; }
    public DateTime CreatedAt { get; set; }

    public static LogEntryDto From(LogEntry e) => new()
    {
        Id = e.Id,
        InternshipId = e.InternshipId,
        StudentId = e.StudentId,
        CompanyId = e.CompanyId,
        Date = e.Date,
        Hours = e.Hours,
        Description = e.Description,
        Status = e.Status,
        ReviewedBy = e.ReviewedBy,
        ReviewedAt = e.ReviewedAt,
        ReviewComment = e.ReviewComment,
        CreatedAt = e.CreatedAt
    };
}

/// <summary>Avance de horas respecto al total requerido.</summary>
public class HoursProgressDto
{
    public string InternshipId { get; set; } = string.Empty;
    public double RequiredHours { get; set; }
    /// <summary>Pendientes + validadas (las rechazadas no cuentan como registradas).</summary>
    public double RegisteredHours { get; set; }
    public double ValidatedHours { get; set; }
    public double PendingHours { get; set; }
    public double RejectedHours { get; set; }
    /// <summary>Horas que faltan por validar para completar el total requerido.</summary>
    public double RemainingHours { get; set; }
    public double PercentValidated { get; set; }
    public bool RequiredHoursCompleted { get; set; }
    public bool HasFinalEvaluation { get; set; }
}
