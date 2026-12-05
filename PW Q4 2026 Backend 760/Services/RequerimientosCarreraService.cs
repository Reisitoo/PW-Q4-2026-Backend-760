using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.Services;

public class RequerimientosCarreraService
{
    public const string CollectionName = "CareerRequirements";

    private readonly CollectionReference _careers;

    public RequerimientosCarreraService(FirebaseService firebase)
    {
        _careers = firebase.GetCollection(CollectionName);
    }

   
    public static string ToId(string? career)
    {
        if (string.IsNullOrWhiteSpace(career)) return string.Empty;

        var decomposed = career.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(c) ? c : '-');
        }
        return Regex.Replace(sb.ToString(), "-+", "-").Trim('-');
    }

    public async Task<List<RequerimientosCarrera>> ListAsync()
    {
        var snapshot = await _careers.GetSnapshotAsync();
        return snapshot.Documents
            .Select(d => d.ConvertTo<RequerimientosCarrera>())
            .OrderBy(c => c.Career)
            .ToList();
    }

    public async Task<RequerimientosCarrera?> FindAsync(string? career)
    {
        var id = ToId(career);
        if (id.Length == 0) return null;

        var snapshot = await _careers.Document(id).GetSnapshotAsync();
        return snapshot.Exists ? snapshot.ConvertTo<RequerimientosCarrera>() : null;
    }

    public async Task<RequerimientosCarrera> RequireAsync(string career) =>
        await FindAsync(career)
        ?? throw AppException.BadRequest(
            $"La carrera '{career.Trim()}' no está registrada. La administracion debe aclarar primero las horas requeridas");

    public async Task<double?> GetRequiredHoursAsync(string? career) =>
        (await FindAsync(career))?.RequiredHours;

    /// <summary>Crea la carrera o actualiza sus horas requeridas.</summary>
    public async Task<RequerimientosCarrera> SetAsync(string career, double requiredHours, string adminId)
    {
        var id = ToId(career);
        if (id.Length == 0) throw AppException.BadRequest("El nombre de la carrera no es válido.");

        var existing = await FindAsync(career);
        var now = DateTime.UtcNow;

        var requirement = new RequerimientosCarrera
        {
            Id = id,
            Career = existing?.Career ?? career.Trim(),
            RequiredHours = requiredHours,
            UpdatedBy = adminId,
            CreatedAt = existing?.CreatedAt ?? now,
            UpdatedAt = now
        };

        await _careers.Document(id).SetAsync(requirement);
        return requirement;
    }
}
