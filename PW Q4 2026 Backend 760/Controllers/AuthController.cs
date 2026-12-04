using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Extensions;
using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth)
    {
        _auth = auth;
    }

    /// <summary>Registro de estudiante (rol por defecto).</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto) =>
        StatusCode(StatusCodes.Status201Created, await _auth.RegisterAsync(dto));

    /// <summary>Registro de empresa: queda pendiente de aprobación por la coordinación.</summary>
    [HttpPost("register-company")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> RegisterCompany(RegisterCompanyDto dto) =>
        StatusCode(StatusCodes.Status201Created, await _auth.RegisterCompanyAsync(dto));

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto) =>
        Ok(await _auth.LoginAsync(dto));

    /// <summary>Envía el correo de recuperación. Siempre responde 200 para no revelar qué correos existen.</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
    {
        await _auth.ForgotPasswordAsync(dto.Email);
        return Ok(new { message = "Si el correo está registrado, recibirá un enlace para restablecer su contraseña." });
    }

    /// <summary>Datos del usuario autenticado (sirve para restaurar la sesión al recargar la app).</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> Me() =>
        Ok(await _auth.GetProfileAsync(User.GetUserId()));

    /// <summary>Renueva el token mientras el actual siga siendo válido.</summary>
    [HttpPost("refresh")]
    [Authorize]
    public async Task<ActionResult<AuthResponseDto>> Refresh() =>
        Ok(await _auth.RefreshAsync(User.GetUserId()));

    /// <summary>El JWT es sin estado: el cierre de sesión real es descartar el token en el cliente.</summary>
    [HttpPost("logout")]
    [Authorize]
    public IActionResult Logout() => NoContent();
}
