using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Constants;

namespace PW_Q4_2026_Backend_760.Models;

[FirestoreData]
public class User
{
    /// <summary>Es el UID de Firebase Authentication y también el id del documento.</summary>
    [FirestoreDocumentId] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string FullName { get; set; } = string.Empty;
    [FirestoreProperty] public string Email { get; set; } = string.Empty;
    [FirestoreProperty] public string Role { get; set; } = Roles.Estudiante;
    [FirestoreProperty] public string? Career { get; set; }
    [FirestoreProperty] public string? AccountNumber { get; set; }
    [FirestoreProperty] public string? CompanyId { get; set; }
    /// <summary>Habilitado por la coordinación para realizar la práctica.</summary>
    [FirestoreProperty] public bool IsEnabledForInternship { get; set; }
    [FirestoreProperty] public bool RequirementsMet { get; set; }
    [FirestoreProperty] public bool IsActive { get; set; } = true;
    [FirestoreProperty] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [FirestoreProperty] public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
