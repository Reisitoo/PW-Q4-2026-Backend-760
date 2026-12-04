using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Constants;

namespace PW_Q4_2026_Backend_760.Models;

[FirestoreData]
public class LogEntry
{
    [FirestoreDocumentId] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string InternshipId { get; set; } = string.Empty;
    [FirestoreProperty] public string StudentId { get; set; } = string.Empty;
    [FirestoreProperty] public string CompanyId { get; set; } = string.Empty;
    /// <summary>Fecha de la actividad. Firestore exige Kind=Utc: usar DateTime.SpecifyKind(valor, DateTimeKind.Utc).</summary>
    [FirestoreProperty] public DateTime Date { get; set; } = DateTime.UtcNow;
    [FirestoreProperty] public double Hours { get; set; }
    [FirestoreProperty] public string Description { get; set; } = string.Empty;
    /// <summary>Una entrada en estado Validada es inmutable.</summary>
    [FirestoreProperty] public string Status { get; set; } = LogEntryStatus.Pendiente;
    [FirestoreProperty] public string? ReviewedBy { get; set; }
    [FirestoreProperty] public DateTime? ReviewedAt { get; set; }
    [FirestoreProperty] public string? ReviewComment { get; set; }
    [FirestoreProperty] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
