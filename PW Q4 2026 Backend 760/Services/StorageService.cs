using Google.Apis.Auth.OAuth2;
using Google.Cloud.Storage.V1;
using Microsoft.Extensions.Options;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Settings;

namespace PW_Q4_2026_Backend_760.Services;

/// <summary>
/// Firebase Storage (Google Cloud Storage). Singleton.
/// Carpetas del proyecto: applications/documents/ (currículums y cartas) e internships/certificates/ (constancias).
/// El bucket se toma de Firebase:StorageBucket (por defecto "{ProjectId}.firebasestorage.app").
/// </summary>
public class StorageService
{
    // Cliente de Google Cloud Storage y nombre del bucket de Firebase.
    private readonly StorageClient _client;
    private readonly string _bucket;

    public StorageService(IOptions<FirebaseSettings> options, IConfiguration configuration, IHostEnvironment environment)
    {
        var settings = options.Value;

        // Usa el mismo JSON de cuenta de servicio que Firebase Admin.
        var credentialsPath = Path.IsPathRooted(settings.CredentialsPath)
            ? settings.CredentialsPath
            : Path.Combine(environment.ContentRootPath, settings.CredentialsPath);

        if (!File.Exists(credentialsPath))
            throw new FileNotFoundException(
                $"No se encontró el archivo de credenciales de Firebase en: {credentialsPath}");

#pragma warning disable CS0618 // GoogleCredential.FromFile sigue funcionando con la cuenta de servicio del proyecto
        _client = StorageClient.Create(GoogleCredential.FromFile(credentialsPath));
#pragma warning restore CS0618

        // Bucket configurable en appsettings; si falta, se deduce del ProjectId.
        var configured = configuration["Firebase:StorageBucket"];
        _bucket = string.IsNullOrWhiteSpace(configured)
            ? $"{settings.ProjectId}.firebasestorage.app"
            : configured.Trim();
    }

    /// <summary>Sube el archivo y devuelve el nombre del objeto guardado (la "ruta" que se persiste en Firestore).</summary>
    public async Task<string> UploadAsync(string objectName, Stream content, string contentType)
    {
        // Sube el contenido; si el objeto ya existe, se sobrescribe.
        await _client.UploadObjectAsync(_bucket, objectName, contentType, content);
        return objectName;
    }

    /// <summary>Descarga un objeto completo a memoria (los documentos están limitados a pocos MB).</summary>
    public async Task<(MemoryStream Content, string ContentType)> DownloadAsync(string objectName)
    {
        try
        {
            // Se descarga a memoria porque los documentos pesan pocos MB.
            var buffer = new MemoryStream();
            var obj = await _client.DownloadObjectAsync(_bucket, objectName, buffer);
            buffer.Position = 0;
            return (buffer, obj.ContentType ?? "application/octet-stream");
        }
        // Storage responde 404 si el objeto no existe: se traduce a un error de la API.
        catch (Google.GoogleApiException ex) when (ex.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw AppException.NotFound("El documento no existe en el almacenamiento.");
        }
    }

    /// <summary>Borra sin lanzar excepciones (limpieza cuando una operación falla después de subir).</summary>
    public async Task DeleteQuietlyAsync(IEnumerable<string?> objectNames)
    {
        // Intenta borrar cada archivo; un fallo individual no detiene a los demás.
        foreach (var name in objectNames.Where(n => !string.IsNullOrWhiteSpace(n)))
        {
            try { await _client.DeleteObjectAsync(_bucket, name); }
            catch { /* ignorar: el archivo huérfano no afecta la integridad de los datos */ }
        }
    }
}
