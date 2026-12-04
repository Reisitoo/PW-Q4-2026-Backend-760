using Google.Cloud.Firestore;

namespace PW_Q4_2026_Backend_760.Models;

/// <summary>Registro de cada cambio de estado (trazabilidad con timestamp).</summary>
[FirestoreData]
public class StatusChange
{
    [FirestoreProperty] public string Status { get; set; } = string.Empty;
    [FirestoreProperty] public string ChangedBy { get; set; } = string.Empty;
    [FirestoreProperty] public DateTime At { get; set; } = DateTime.UtcNow;
    [FirestoreProperty] public string? Comment { get; set; }
}
