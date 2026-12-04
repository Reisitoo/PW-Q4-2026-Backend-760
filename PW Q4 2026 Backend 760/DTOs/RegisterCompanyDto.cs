using System.ComponentModel.DataAnnotations;

namespace PW_Q4_2026_Backend_760.DTOs;

/// <summary>Registro de empresa. Queda en estado Pendiente hasta que la coordinación la apruebe.</summary>
public class RegisterCompanyDto
{
    /// <summary>Nombre del responsable de la empresa.</summary>
    [Required(ErrorMessage = "El nombre del responsable es obligatorio.")]
    [StringLength(100, MinimumLength = 3)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [MinLength(6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre de la empresa es obligatorio.")]
    [StringLength(150, MinimumLength = 2)]
    public string CompanyName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    public string Phone { get; set; } = string.Empty;

    public string? Address { get; set; }
    public string? Description { get; set; }
}
