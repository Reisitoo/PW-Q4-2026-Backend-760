using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Constants;

namespace PW_Q4_2026_Backend_760.Models;

[FirestoreData]
public class Position
{
    [FirestoreDocumentId] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string CompanyId { get; set; } = string.Empty;
    [FirestoreProperty] public string CompanyName { get; set; } = string.Empty;
    /// <summary>Puesto.</summary>
    [FirestoreProperty] public string Title { get; set; } = string.Empty;
    [FirestoreProperty] public string Career { get; set; } = string.Empty;
    [FirestoreProperty] public int TotalSlots { get; set; }
    /// <summary>Cupos ya ocupados. Cupos disponibles = TotalSlots - FilledSlots.</summary>
    [FirestoreProperty] public int FilledSlots { get; set; }
    [FirestoreProperty] public string Modality { get; set; } = PositionModality.Presencial;
    [FirestoreProperty] public string Location { get; set; } = string.Empty;
    [FirestoreProperty] public string Schedule { get; set; } = string.Empty;
    [FirestoreProperty] public string Duration { get; set; } = string.Empty;
    [FirestoreProperty] public string Functions { get; set; } = string.Empty;
    [FirestoreProperty] public string Status { get; set; } = PositionStatus.EnRevision;
    [FirestoreProperty] public List<StatusChange> StatusHistory { get; set; } = new();
    [FirestoreProperty] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [FirestoreProperty] public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    [FirestoreProperty] public DateTime? PublishedAt { get; set; }
}
