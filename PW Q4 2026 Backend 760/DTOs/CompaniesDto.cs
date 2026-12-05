using System.ComponentModel.DataAnnotations;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.DTOs;

public class CompaniesDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ContactEmail { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string OwnerUserId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public static CompaniesDto From(Company c) => new()
{
        Id = c.Id,
        Name = c.Name,
        Description = c.Description,
        ContactEmail = c.ContactEmail,
        Phone = c.Phone,
        Address = c.Address,
        OwnerUserId = c.OwnerUserId,
        Status = c.Status,
        IsActive = c.IsActive,
        ReviewedBy = c.ReviewedBy,
        ReviewedAt = c.ReviewedAt,
        CreatedAt = c.CreatedAt
    };
}
    public class ActualizarCompaniesDto
{
    [StringLength(150, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres")]
    public string? Name { get; set; }

    [EmailAddress(ErrorMessage = "Este correo no es permitido")]
    public string? ContactEmail { get; set; }

    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Description { get; set; }
}
