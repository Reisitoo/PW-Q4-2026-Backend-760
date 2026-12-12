using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Constants;

namespace PW_Q4_2026_Backend_760.Models;

[FirestoreData]
public class Application
{
    [FirestoreDocumentId] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string StudentId { get; set; } = string.Empty;
    [FirestoreProperty] public string StudentName { get; set; } = string.Empty;
    [FirestoreProperty] public string PositionId { get; set; } = string.Empty;
    [FirestoreProperty] public string PositionTitle { get; set; } = string.Empty;
    [FirestoreProperty] public string CompanyName { get; set; } = string.Empty;
    [FirestoreProperty] public string CompanyId { get; set; } = string.Empty;
    [FirestoreProperty] public string Status { get; set; } = ApplicationStatus.Enviada;
    /// <summary>Rutas en Firebase Storage (/applications/documents/...).</summary>
    [FirestoreProperty] public string? ResumePath { get; set; }
    [FirestoreProperty] public string? CoverLetterPath { get; set; }
    [FirestoreProperty] public DateTime? OfferSentAt { get; set; }
    [FirestoreProperty] public List<StatusChange> StatusHistory { get; set; } = new();
    [FirestoreProperty] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [FirestoreProperty] public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
