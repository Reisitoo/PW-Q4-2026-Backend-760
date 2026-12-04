using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Settings;

namespace PW_Q4_2026_Backend_760.Services;

/// <summary>
/// Firebase Authentication mediante su API REST (Identity Toolkit).
/// Firebase guarda y verifica las contraseñas y envía el correo de recuperación;
/// la API emite luego su propio JWT con el rol del usuario.
/// </summary>
public class FirebaseAuthService
{
    private const string BaseUrl = "https://identitytoolkit.googleapis.com/v1/accounts:";

    private readonly HttpClient _http;
    private readonly FirebaseSettings _settings;

    public FirebaseAuthService(HttpClient http, IOptions<FirebaseSettings> options)
    {
        _http = http;
        _settings = options.Value;
    }

    /// <summary>Crea la cuenta en Firebase Auth y devuelve su UID.</summary>
    public async Task<string> SignUpAsync(string email, string password)
    {
        var result = await SendAsync("signUp", new { email, password, returnSecureToken = true });
        if (!result.Ok) throw MapError(result.Error);
        return result.Body.GetProperty("localId").GetString()!;
    }

    /// <summary>Verifica correo y contraseña y devuelve el UID.</summary>
    public async Task<string> SignInAsync(string email, string password)
    {
        var result = await SendAsync("signInWithPassword", new { email, password, returnSecureToken = true });
        if (!result.Ok) throw MapError(result.Error);
        return result.Body.GetProperty("localId").GetString()!;
    }

    /// <summary>Envía el correo de restablecimiento. Si el correo no existe no falla (no revela qué cuentas existen).</summary>
    public async Task SendPasswordResetAsync(string email)
    {
        var result = await SendAsync("sendOobCode", new { requestType = "PASSWORD_RESET", email });
        if (!result.Ok && CodeOf(result.Error) != "EMAIL_NOT_FOUND")
        {
            throw MapError(result.Error);
        }
    }

    private async Task<(bool Ok, JsonElement Body, string Error)> SendAsync(string action, object payload)
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            throw new AppException(StatusCodes.Status500InternalServerError,
                "Firebase:ApiKey no está configurada en el servidor.");
        }

        HttpResponseMessage response;
        try
        {
            response = await _http.PostAsJsonAsync($"{BaseUrl}{action}?key={_settings.ApiKey}", payload);
        }
        catch (HttpRequestException)
        {
            throw new AppException(StatusCodes.Status502BadGateway,
                "No se pudo contactar el servicio de autenticación.");
        }

        using (response)
        {
            var text = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement.Clone();

            if (response.IsSuccessStatusCode)
            {
                return (true, root, string.Empty);
            }

            var error = root.TryGetProperty("error", out var errorElement)
                        && errorElement.TryGetProperty("message", out var messageElement)
                ? messageElement.GetString() ?? string.Empty
                : string.Empty;

            return (false, root, error);
        }
    }

    private static string CodeOf(string error) => error.Split(':', 2)[0].Trim();

    private static AppException MapError(string error)
    {
        var code = CodeOf(error);
        return code switch
        {
            "EMAIL_EXISTS" => AppException.Conflict("El correo ya está registrado."),
            "INVALID_LOGIN_CREDENTIALS" or "INVALID_PASSWORD" or "EMAIL_NOT_FOUND" =>
                AppException.Unauthorized("Correo o contraseña incorrectos."),
            "USER_DISABLED" => AppException.Forbidden("La cuenta está deshabilitada."),
            "WEAK_PASSWORD" => AppException.BadRequest("La contraseña es muy débil (mínimo 6 caracteres)."),
            "INVALID_EMAIL" => AppException.BadRequest("El correo no es válido."),
            "TOO_MANY_ATTEMPTS_TRY_LATER" => new AppException(StatusCodes.Status429TooManyRequests,
                "Demasiados intentos. Intente de nuevo más tarde."),
            _ => new AppException(StatusCodes.Status502BadGateway,
                $"Error del servicio de autenticación ({(string.IsNullOrEmpty(code) ? "desconocido" : code)}).")
        };
    }
}
