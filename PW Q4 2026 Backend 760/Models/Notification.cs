using Google.Cloud.Firestore;

namespace PW_Q4_2026_Backend_760.Models;

/// <summary>Notificación para un usuario (cambio de estado de postulación, oferta, nueva postulación...).</summary>
[FirestoreData]
public class Notification
{
    // El id lo genera Firestore y se rellena al leer el documento.
    [FirestoreDocumentId] public string Id { get; set; } = string.Empty;
    /// <summary>Usuario que recibe la notificación.</summary>
    [FirestoreProperty] public string UserId { get; set; } = string.Empty;
    [FirestoreProperty] public string Type { get; set; } = string.Empty;
    [FirestoreProperty] public string Title { get; set; } = string.Empty;
    [FirestoreProperty] public string Message { get; set; } = string.Empty;
    [FirestoreProperty] public string? ApplicationId { get; set; }
    [FirestoreProperty] public string? PositionId { get; set; }
    [FirestoreProperty] public bool IsRead { get; set; }
    [FirestoreProperty] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [FirestoreProperty] public DateTime? ReadAt { get; set; }
}

// Tipos de notificación; el frontend puede usarlos para elegir ícono o destino.
public static class NotificationType
{
    public const string NuevaPostulacion = "NuevaPostulacion";       // para la empresa
    public const string EstadoPostulacion = "EstadoPostulacion";     // para el estudiante
    public const string OfertaRecibida = "OfertaRecibida";           // para el estudiante
    public const string OfertaAceptada = "OfertaAceptada";           // para la empresa
    public const string OfertaRechazada = "OfertaRechazada";         // para la empresa
    public const string PracticaFinalizada = "PracticaFinalizada";   // para el estudiante (constancia lista)
}
