using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Extensions;
using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Controllers;

/// <summary>Notificaciones del usuario autenticado (cualquier rol). Nadie puede leer las de otro usuario.</summary>
[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    // Servicio que lee y actualiza la colección Notifications.
    private readonly NotificationsService _notifications;

    public NotificationsController(NotificationsService notifications)
    {
        _notifications = notifications;
    }

    /// <summary>Últimas 100 notificaciones. ?unread=true para solo las no leídas.</summary>
    [HttpGet]
    public async Task<ActionResult<List<NotificationDto>>> List([FromQuery] bool? unread)
    {
        // Siempre se filtra por el usuario del token: nadie ve notificaciones ajenas.
        var list = await _notifications.ListAsync(User.GetUserId(), unread);
        return Ok(list.Select(NotificationDto.From).ToList());
    }

    /// <summary>Cantidad de no leídas (para el contador de la campana).</summary>
    [HttpGet("unread-count")]
    public async Task<ActionResult<object>> UnreadCount() =>
        // Número usado por el contador de la campana en el frontend.
        Ok(new { count = await _notifications.CountUnreadAsync(User.GetUserId()) });

    [HttpPut("{id}/read")]
    public async Task<ActionResult<NotificationDto>> MarkRead(string id) =>
        // Marca una notificación propia como leída.
        Ok(NotificationDto.From(await _notifications.MarkReadAsync(User.GetUserId(), id)));

    [HttpPut("read-all")]
    public async Task<ActionResult<object>> MarkAllRead() =>
        // Marca todas las no leídas del usuario y devuelve cuántas fueron.
        Ok(new { updated = await _notifications.MarkAllReadAsync(User.GetUserId()) });
}
