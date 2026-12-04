namespace PW_Q4_2026_Backend_760.Settings;

public class JwtSettings
{
    public const string Section = "Jwt";
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "SIGEPP.Api";
    public string Audience { get; set; } = "SIGEPP.Client";
    public int ExpiresMinutes { get; set; } = 60;
}

public class FirebaseSettings
{
    public const string Section = "Firebase";
    public string ProjectId { get; set; } = string.Empty;
    /// <summary>Ruta del JSON de la cuenta de servicio, relativa a la carpeta del proyecto.</summary>
    public string CredentialsPath { get; set; } = "Config/firebase-credentials.json";
    /// <summary>Web API Key del proyecto de Firebase (se guarda en user-secrets).</summary>
    public string ApiKey { get; set; } = string.Empty;
}
