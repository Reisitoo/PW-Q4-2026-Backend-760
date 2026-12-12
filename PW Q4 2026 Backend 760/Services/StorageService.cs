using System.Security.Cryptography;
using System.Text;
using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.Services;

/// <summary>
/// Almacenamiento de archivos sobre Firestore (colección StoredFiles), en lugar de Firebase Storage,
/// que requiere el plan de pago Blaze. Mantiene la misma interfaz y las mismas rutas lógicas:
/// applications/documents/ (currículums y cartas) e internships/certificates/ (constancias).
/// Cada archivo es un documento; Firestore limita un documento a 1 MiB, por eso el tope es MaxBytes.
/// Los archivos solo se descargan a través de los endpoints autorizados de la API. Singleton.
/// </summary>
public class StorageService
{
    /// <summary>Tamaño máximo por archivo (900 KB), con margen bajo el límite de 1 MiB por documento.</summary>
    public const int MaxBytes = 900 * 1024;

    private const string CollectionName = "StoredFiles";

    private readonly CollectionReference _files;

    public StorageService(FirebaseService firebase)
    {
        _files = firebase.GetCollection(CollectionName);
    }

    // Los ids de documento no admiten "/", así que se usa el hash del nombre lógico.
    private static string DocumentId(string objectName) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(objectName)));

    /// <summary>Guarda el archivo y devuelve el nombre lógico (la "ruta" que se persiste). Si existe, se sobrescribe.</summary>
    public async Task<string> UploadAsync(string objectName, Stream content, string contentType)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer);

        if (buffer.Length > MaxBytes)
            throw AppException.BadRequest($"El archivo no puede superar los {MaxBytes / 1024} KB.");

        var file = new StoredFile
        {
            Name = objectName,
            ContentType = contentType,
            Size = buffer.Length,
            Data = buffer.ToArray(),
            CreatedAt = DateTime.UtcNow
        };

        await _files.Document(DocumentId(objectName)).SetAsync(file);
        return objectName;
    }

    /// <summary>Lee el archivo completo a memoria (están limitados a MaxBytes).</summary>
    public async Task<(MemoryStream Content, string ContentType)> DownloadAsync(string objectName)
    {
        var snapshot = await _files.Document(DocumentId(objectName)).GetSnapshotAsync();
        if (!snapshot.Exists)
            throw AppException.NotFound("El documento no existe en el almacenamiento.");

        var file = snapshot.ConvertTo<StoredFile>();
        return (new MemoryStream(file.Data), file.ContentType);
    }

    /// <summary>Borra sin lanzar excepciones (limpieza cuando una operación falla después de subir).</summary>
    public async Task DeleteQuietlyAsync(IEnumerable<string?> objectNames)
    {
        foreach (var name in objectNames.Where(n => !string.IsNullOrWhiteSpace(n)))
        {
            try { await _files.Document(DocumentId(name!)).DeleteAsync(); }
            catch { /* ignorar: un archivo huérfano no afecta la integridad de los datos */ }
        }
    }
}
