using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.Services;

/// <summary>
/// Notificaciones por usuario. Otros módulos pueden usar <see cref="Stage"/> dentro de su transacción
/// (la notificación se confirma o se descarta junto con el cambio) o <see cref="CreateAsync"/> fuera de ella.
/// </summary>
public class NotificationsService
{
    private readonly FirebaseService _firebase;
    // Colección Notifications de Firestore.
    private readonly CollectionReference _notifications;

    public NotificationsService(FirebaseService firebase)
    {
        _firebase = firebase;
        _notifications = firebase.GetCollection(Collections.Notifications);
    }

    /// <summary>Agrega la notificación a una transacción en curso (llamar después de todas las lecturas).</summary>
    public void Stage(Transaction transaction, string userId, string type, string title, string message,
        string? applicationId = null, string? positionId = null) =>
        transaction.Create(_notifications.Document(), Build(userId, type, title, message, applicationId, positionId));

    public async Task CreateAsync(string userId, string type, string title, string message,
        string? applicationId = null, string? positionId = null) =>
        await _notifications.AddAsync(Build(userId, type, title, message, applicationId, positionId));

    public async Task<List<Notification>> ListAsync(string userId, bool? unreadOnly)
    {
        // Filtra por usuario y, opcionalmente, solo por las no leídas.
        Query query = _notifications.WhereEqualTo(nameof(Notification.UserId), userId);
        if (unreadOnly == true) query = query.WhereEqualTo(nameof(Notification.IsRead), false);

        // Se ordena en memoria para no exigir un índice compuesto en Firestore.
        var snapshot = await query.GetSnapshotAsync();
        return snapshot.Documents
            .Select(d => d.ConvertTo<Notification>())
            .OrderByDescending(n => n.CreatedAt)
            .Take(100)
            .ToList();
    }

    public async Task<int> CountUnreadAsync(string userId)
    {
        // Cuenta únicamente las no leídas del usuario.
        var snapshot = await _notifications
            .WhereEqualTo(nameof(Notification.UserId), userId)
            .WhereEqualTo(nameof(Notification.IsRead), false)
            .GetSnapshotAsync();
        return snapshot.Count;
    }

    public async Task<Notification> MarkReadAsync(string userId, string id)
    {
        var docRef = _notifications.Document(id);
        var snapshot = await docRef.GetSnapshotAsync();
        if (!snapshot.Exists) throw AppException.NotFound("Notificación no encontrada.");

        var notification = snapshot.ConvertTo<Notification>();
        // Responde 404 (no 403) para no revelar que la notificación existe.
        if (notification.UserId != userId) throw AppException.NotFound("Notificación no encontrada.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await docRef.SetAsync(notification);
        }
        return notification;
    }

    public async Task<int> MarkAllReadAsync(string userId)
    {
        var snapshot = await _notifications
            .WhereEqualTo(nameof(Notification.UserId), userId)
            .WhereEqualTo(nameof(Notification.IsRead), false)
            .GetSnapshotAsync();
        if (snapshot.Count == 0) return 0;

        var now = DateTime.UtcNow;
        // Un solo batch actualiza todas las notificaciones en una operación.
        var batch = _firebase.Db.StartBatch();
        foreach (var doc in snapshot.Documents)
        {
            batch.Update(doc.Reference, new Dictionary<string, object>
            {
                [nameof(Notification.IsRead)] = true,
                [nameof(Notification.ReadAt)] = now
            });
        }
        await batch.CommitAsync();
        return snapshot.Count;
    }

    // Fábrica común para crear el documento de notificación (sin leer, con fecha actual).
    private static Notification Build(string userId, string type, string title, string message,
        string? applicationId, string? positionId) => new()
        {
            UserId = userId,
            Type = type,
            Title = title,
            Message = message,
            ApplicationId = applicationId,
            PositionId = positionId,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
}
