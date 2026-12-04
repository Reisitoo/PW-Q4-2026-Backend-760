using System.ComponentModel.DataAnnotations;

namespace PW_Q4_2026_Backend_760.DTOs;

public class UpdateUserDto
{
    [StringLength(100, MinimumLength = 3)]
    public string? FullName { get; set; }
    public string? Career { get; set; }
    public string? AccountNumber { get; set; }
}

/// <summary>Datos con los que la coordinación habilita a un estudiante para la práctica.</summary>
public class EnableStudentDto
{
    [Required(ErrorMessage = "La carrera es obligatoria.")]
    public string Career { get; set; } = string.Empty;

    [Required(ErrorMessage = "El número de cuenta es obligatorio.")]
    public string AccountNumber { get; set; } = string.Empty;

    /// <summary>Debe ser true: el estudiante cumple los requisitos.</summary>
    public bool RequirementsMet { get; set; }
}
