using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Constants;

namespace PW_Q4_2026_Backend_760.Models;

[FirestoreData]
public class Company
{
    [FirestoreDocumentId] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string Name { get; set; } = string.Empty;
    [FirestoreProperty] public string? Description { get; set; }
    [FirestoreProperty] public string ContactEmail { get; set; } = string.Empty;
    [FirestoreProperty] public string Phone { get; set; } = string.Empty;
    [FirestoreProperty] public string? Address { get; set; }
    /// <summary>UID del usuario responsable de la empresa.</summary>
    [FirestoreProperty] public string OwnerUserId { get; set; } = string.Empty;
    [FirestoreProperty] public string Status { get; set; } = CompanyStatus.Pendiente;
    [FirestoreProperty] public bool IsActive { get; set; } = true;
    [FirestoreProperty] public string? ReviewedBy { get; set; }
    [FirestoreProperty] public DateTime? ReviewedAt { get; set; }
    [FirestoreProperty] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [FirestoreProperty] public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
