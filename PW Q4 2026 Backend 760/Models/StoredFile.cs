using Google.Cloud.Firestore;

namespace PW_Q4_2026_Backend_760.Models;

/// <summary>Archivo guardado en Firestore (colección StoredFiles). El id del documento es el hash SHA-256 del nombre lógico.</summary>
[FirestoreData]
public class StoredFile
{
    [FirestoreDocumentId] public string Id { get; set; } = string.Empty;
    /// <summary>Ruta lógica, por ejemplo applications/documents/{id}/resume_xxx.pdf.</summary>
    [FirestoreProperty] public string Name { get; set; } = string.Empty;
    [FirestoreProperty] public string ContentType { get; set; } = "application/octet-stream";
    [FirestoreProperty] public long Size { get; set; }
    [FirestoreProperty] public byte[] Data { get; set; } = Array.Empty<byte>();
    [FirestoreProperty] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
