using Google.Cloud.Firestore;

namespace PW_Q4_2026_Backend_760.Models;

[FirestoreData]
public class RequerimientosCarrera
{
    [FirestoreDocumentId] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string Career { get; set; } = string.Empty;
    [FirestoreProperty] public double RequiredHours { get; set; }
    [FirestoreProperty] public string UpdatedBy { get; set; } = string.Empty;
    [FirestoreProperty] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [FirestoreProperty] public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}


