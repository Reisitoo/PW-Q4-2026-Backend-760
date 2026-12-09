using System.ComponentModel.DataAnnotations;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.DTOs;

/// <summary>La empresa registra la evaluación final del practicante.</summary>
public class RegisterEvaluationDto
{
    [Required(ErrorMessage = "La evaluación es obligatoria.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "La evaluación debe tener entre 10 y 2000 caracteres.")]
    public string Evaluation { get; set; } = string.Empty;

    // double? + Required: si no se envía, el error es "obligatoria" en vez de asumir 0.
    [Required(ErrorMessage = "La calificación es obligatoria.")]
    [Range(0, 100, ErrorMessage = "La calificación debe estar entre 0 y 100.")]
    public double? Score { get; set; }
}

public class DeclineOfferDto
{
    [StringLength(500, ErrorMessage = "El comentario no puede superar los 500 caracteres.")]
    public string? Comment { get; set; }
}

public class InternshipDto
{
    public string Id { get; set; } = string.Empty;
    public string ApplicationId { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string? Career { get; set; }
    public string PositionId { get; set; } = string.Empty;
    public string PositionTitle { get; set; } = string.Empty;
    public string CompanyId { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public double RequiredHours { get; set; }
    /// <summary>Horas validadas (suma de la bitácora). Solo se calcula en el detalle y al cerrar.</summary>
    public double? ValidatedHours { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? FinalEvaluation { get; set; }
    public double? FinalScore { get; set; }
    public DateTime? EvaluatedAt { get; set; }
    /// <summary>Indica si ya existe constancia, sin revelar su ruta interna en Storage.</summary>
    public bool HasCertificate { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public List<StatusChange> StatusHistory { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Convierte el modelo de Firestore al DTO público.
    public static InternshipDto From(Internship i, double? validatedHours = null) => new()
    {
        Id = i.Id,
        ApplicationId = i.ApplicationId,
        StudentId = i.StudentId,
        StudentName = i.StudentName,
        Career = i.Career,
        PositionId = i.PositionId,
        PositionTitle = i.PositionTitle,
        CompanyId = i.CompanyId,
        CompanyName = i.CompanyName,
        RequiredHours = i.RequiredHours,
        ValidatedHours = validatedHours,
        Status = i.Status,
        FinalEvaluation = i.FinalEvaluation,
        FinalScore = i.FinalScore,
        EvaluatedAt = i.EvaluatedAt,
        HasCertificate = !string.IsNullOrEmpty(i.CertificatePath),
        StartedAt = i.StartedAt,
        FinishedAt = i.FinishedAt,
        StatusHistory = i.StatusHistory,
        CreatedAt = i.CreatedAt,
        UpdatedAt = i.UpdatedAt
    };
}
