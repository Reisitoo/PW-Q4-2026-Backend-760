using System.Security.Claims;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.Infrastructure;

namespace PW_Q4_2026_Backend_760.Extensions;

///Atajos para leer los datos del usuario autenticado: User.GetUserId(), User.GetRole(), User.GetCompanyId().
public static class UserClaimsExtensions
{
    public static string GetUserId(this ClaimsPrincipal principal) =>
        principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? throw AppException.Unauthorized("Token inválido.");

    public static string GetRole(this ClaimsPrincipal principal) =>
        principal.FindFirst(ClaimTypes.Role)?.Value
        ?? throw AppException.Unauthorized("Token inválido.");

    ///Id de la empresa del usuario (solo usuarios con rol Empresa).
    public static string? GetCompanyId(this ClaimsPrincipal principal) =>
        principal.FindFirst(AppClaims.CompanyId)?.Value;
}
