using Google.Cloud.Firestore;
using Microsoft.Extensions.Options;
using PW_Q4_2026_Backend_760.Settings;

namespace PW_Q4_2026_Backend_760.Services;

/// <summary>Acceso a Firestore. Registrado como Singleton. Para transacciones usar <see cref="Db"/>.RunTransactionAsync(...).</summary>
public class FirebaseService
{
    public FirestoreDb Db { get; }

    public FirebaseService(IOptions<FirebaseSettings> options, IHostEnvironment environment)
    {
        var settings = options.Value;

        var credentialsPath = Path.IsPathRooted(settings.CredentialsPath)
            ? settings.CredentialsPath
            : Path.Combine(environment.ContentRootPath, settings.CredentialsPath);

        if (!File.Exists(credentialsPath))
        {
            throw new FileNotFoundException(
                $"No se encontró el archivo de credenciales de Firebase en: {credentialsPath}");
        }

        Db = new FirestoreDbBuilder
        {
            ProjectId = settings.ProjectId,
            CredentialsPath = credentialsPath
        }.Build();
    }

    public CollectionReference GetCollection(string collectionName) => Db.Collection(collectionName);
}
