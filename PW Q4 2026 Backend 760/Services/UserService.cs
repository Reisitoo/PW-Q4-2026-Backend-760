using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.Services;

public class UserService
{
    private readonly CollectionReference _users;

    public UserService(FirebaseService firebase)
    {
        _users = firebase.GetCollection(Collections.Users);
    }

    public async Task<User?> GetByIdAsync(string id)
    {
        var snapshot = await _users.Document(id).GetSnapshotAsync();
        return snapshot.Exists ? snapshot.ConvertTo<User>() : null;
    }

    public async Task<User> GetOrThrowAsync(string id) =>
        await GetByIdAsync(id) ?? throw AppException.NotFound("Usuario no encontrado.");

    /// <summary>Crea o reemplaza el documento del usuario (el id es el UID de Firebase).</summary>
    public async Task SaveAsync(User user)
    {
        user.UpdatedAt = DateTime.UtcNow;
        await _users.Document(user.Id).SetAsync(user);
    }

    public async Task<List<User>> ListAsync(string? role, bool? enabled, bool? active)
    {
        Query query = _users;

        if (!string.IsNullOrWhiteSpace(role))
            query = query.WhereEqualTo(nameof(User.Role), role);
        if (enabled.HasValue)
            query = query.WhereEqualTo(nameof(User.IsEnabledForInternship), enabled.Value);
        if (active.HasValue)
            query = query.WhereEqualTo(nameof(User.IsActive), active.Value);

        var snapshot = await query.GetSnapshotAsync();
        return snapshot.Documents
            .Select(d => d.ConvertTo<User>())
            .OrderBy(u => u.FullName)
            .ToList();
    }
}
