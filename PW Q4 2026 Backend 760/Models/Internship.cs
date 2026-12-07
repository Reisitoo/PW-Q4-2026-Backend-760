using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Constants;

namespace PW_Q4_2026_Backend_760.Models;

[FirestoreData]
public class Internship
{
    [FirestoreDocumentId] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string StudentId { get; set; } = string.Empty;
    [FirestoreProperty] public string PositionId { get; set; } = string.Empty;
    [FirestoreProperty] public string CompanyId { get; set; } = string.Empty;
    [FirestoreProperty] public string ApplicationId { get; set; } = string.Empty;
    // Datos copiados al iniciar la práctica para mostrarla sin leer otras colecciones.
    [FirestoreProperty] public string StudentName { get; set; } = string.Empty;
    [FirestoreProperty] public string? Career { get; set; }
    [FirestoreProperty] public string PositionTitle { get; set; } = string.Empty;
    [FirestoreProperty] public string CompanyName { get; set; } = string.Empty;
    [FirestoreProperty] public double RequiredHours { get; set; }
    [FirestoreProperty] public string Status { get; set; } = InternshipStatus.EnCurso;
    [FirestoreProperty] public string? FinalEvaluation { get; set; }
    [FirestoreProperty] public double? FinalScore { get; set; }
    [FirestoreProperty] public DateTime? EvaluatedAt { get; set; }
    /// <summary>Ruta en Storage (/internships/certificates/...).</summary>
    [FirestoreProperty] public string? CertificatePath { get; set; }
    [FirestoreProperty] public string? ClosedBy { get; set; }
    [FirestoreProperty] public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    [FirestoreProperty] public DateTime? FinishedAt { get; set; }
    [FirestoreProperty] public List<StatusChange> StatusHistory { get; set; } = new();
    [FirestoreProperty] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [FirestoreProperty] public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
