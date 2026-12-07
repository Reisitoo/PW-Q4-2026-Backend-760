using System.ComponentModel.DataAnnotations;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.DTOs;

/// <summary>Postulación (multipart/form-data): plaza + currículum y carta de presentación.</summary>
public class ApplyDto
{
    [Required(ErrorMessage = "La plaza es obligatoria.")]
    public string PositionId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe adjuntar su currículum.")]
    public IFormFile? Resume { get; set; }

    /// <summary>Opcional por defecto (ver ApplicationsService.CoverLetterRequired).</summary>
    public IFormFile? CoverLetter { get; set; }
}

/// <summary>La empresa mueve la postulación a Preseleccionada, Entrevista o Rechazada. La oferta tiene su propio endpoint.</summary>
public class ChangeApplicationStatusDto
{
    [Required(ErrorMessage = "El nuevo estado es obligatorio.")]
    // Solo estos tres estados; "Seleccionada" se alcanza únicamente enviando la oferta.
    [AllowedValues(ApplicationStatus.Preseleccionada, ApplicationStatus.Entrevista, ApplicationStatus.Rechazada,
        ErrorMessage = "El estado debe ser Preseleccionada, Entrevista o Rechazada. Para seleccionar use el envío de oferta.")]
    public string Status { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "El comentario no puede superar los 500 caracteres.")]
    public string? Comment { get; set; }
}

public class SendOfferDto
{
    /// <summary>Mensaje opcional para el estudiante junto con la oferta.</summary>
    [StringLength(500, ErrorMessage = "El mensaje no puede superar los 500 caracteres.")]
    public string? Message { get; set; }
}

public class ApplicationDto
{
    public string Id { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    /// <summary>Perfil del estudiante: solo se llena para empresa y administrador.</summary>
    public string? StudentEmail { get; set; }
    public string? StudentCareer { get; set; }
    public string? StudentAccountNumber { get; set; }
    public string PositionId { get; set; } = string.Empty;
    public string PositionTitle { get; set; } = string.Empty;
    public string CompanyId { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    // Indican si hay documento adjunto sin revelar su ruta interna en Storage.
    public bool HasResume { get; set; }
    public bool HasCoverLetter { get; set; }
    public DateTime? OfferSentAt { get; set; }
    public List<StatusChange> StatusHistory { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Convierte el modelo de Firestore al DTO; el perfil del estudiante solo se incluye para empresa y admin.
    public static ApplicationDto From(Application a, User? studentProfile = null) => new()
    {
        Id = a.Id,
        StudentId = a.StudentId,
        StudentName = a.StudentName,
        StudentEmail = studentProfile?.Email,
        StudentCareer = studentProfile?.Career,
        StudentAccountNumber = studentProfile?.AccountNumber,
        PositionId = a.PositionId,
        PositionTitle = a.PositionTitle,
        CompanyId = a.CompanyId,
        CompanyName = a.CompanyName,
        Status = a.Status,
        HasResume = !string.IsNullOrEmpty(a.ResumePath),
        HasCoverLetter = !string.IsNullOrEmpty(a.CoverLetterPath),
        OfferSentAt = a.OfferSentAt,
        StatusHistory = a.StatusHistory,
        CreatedAt = a.CreatedAt,
        UpdatedAt = a.UpdatedAt
    };
}

public class NotificationDto
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ApplicationId { get; set; }
    public string? PositionId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }

    // Convierte la notificación del modelo al DTO público.
    public static NotificationDto From(Notification n) => new()
    {
        Id = n.Id,
        Type = n.Type,
        Title = n.Title,
        Message = n.Message,
        ApplicationId = n.ApplicationId,
        PositionId = n.PositionId,
        IsRead = n.IsRead,
        CreatedAt = n.CreatedAt
    };
}
