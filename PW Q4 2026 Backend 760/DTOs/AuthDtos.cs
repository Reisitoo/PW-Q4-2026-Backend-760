using System.ComponentModel.DataAnnotations;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.DTOs;

public class ForgotPasswordDto
{
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    public string Email { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserDto User { get; set; } = new();
}

public class UserDto
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? Career { get; set; }
    public string? AccountNumber { get; set; }
    public string? CompanyId { get; set; }
    public bool IsEnabledForInternship { get; set; }
    public bool RequirementsMet { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    public static UserDto From(User u) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email,
        Role = u.Role,
        Career = u.Career,
        AccountNumber = u.AccountNumber,
        CompanyId = u.CompanyId,
        IsEnabledForInternship = u.IsEnabledForInternship,
        RequirementsMet = u.RequirementsMet,
        IsActive = u.IsActive,
        CreatedAt = u.CreatedAt
    };
}
