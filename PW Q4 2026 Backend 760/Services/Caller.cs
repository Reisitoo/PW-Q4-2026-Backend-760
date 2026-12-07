using System.Security.Claims;
using PW_Q4_2026_Backend_760.Extensions;

namespace PW_Q4_2026_Backend_760.Services;

public sealed record Caller(string UserId, string Role, string? CompanyId)
{
    public static Caller From(ClaimsPrincipal principal) =>
        new(principal.GetUserId(), principal.GetRole(), principal.GetCompanyId());
}
