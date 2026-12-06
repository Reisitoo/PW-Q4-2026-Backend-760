using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Extensions;
using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Controllers;

/// <summary>Bitácora de actividades, validación de horas, progreso y evaluación final.</summary>
[ApiController]
[Route("api")]
[Authorize]
public class LogbookController : ControllerBase
{
    private readonly LogbookService _logbook;

    public LogbookController(LogbookService logbook)
    {
        _logbook = logbook;
    }

    /// <summary>[Estudiante] Registra una actividad (fecha, horas y descripción). Queda Pendiente.</summary>
    [HttpPost("internships/{internshipId}/logbook")]
    [Authorize(Roles = Roles.Estudiante)]
    public async Task<ActionResult<LogEntryDto>> Create(string internshipId, CreateLogEntryDto dto)
    {
        var entry = await _logbook.CreateAsync(internshipId, User.GetUserId(), dto);
        return StatusCode(StatusCodes.Status201Created, LogEntryDto.From(entry));
    }

    /// <summary>[Estudiante/Empresa/Admin] Lista la bitácora de una práctica. Filtro opcional: status.</summary>
    [HttpGet("internships/{internshipId}/logbook")]
    public async Task<ActionResult<List<LogEntryDto>>> List(string internshipId, [FromQuery] string? status)
    {
        var list = await _logbook.ListAsync(internshipId, User.GetUserId(), User.GetRole(), status);
        return Ok(list.Select(LogEntryDto.From).ToList());
    }

    /// <summary>Horas registradas, validadas y pendientes respecto al total requerido.</summary>
    [HttpGet("internships/{internshipId}/logbook/progress")]
    public async Task<ActionResult<HoursProgressDto>> Progress(string internshipId) =>
        Ok(await _logbook.GetProgressAsync(internshipId, User.GetUserId(), User.GetRole()));

    /// <summary>[Estudiante] Corrige una entrada Pendiente o Rechazada. Una Validada responde 409.</summary>
    [HttpPut("logbook/{id}")]
    [Authorize(Roles = Roles.Estudiante)]
    public async Task<ActionResult<LogEntryDto>> Update(string id, CreateLogEntryDto dto) =>
        Ok(LogEntryDto.From(await _logbook.UpdateAsync(id, User.GetUserId(), dto)));

    /// <summary>[Empresa] Valida las horas (comentario opcional). Desde aquí la entrada es inmutable.</summary>
    [HttpPut("logbook/{id}/validate")]
    [Authorize(Roles = Roles.Empresa)]
    public async Task<ActionResult<LogEntryDto>> Validate(string id, [FromBody] ValidateLogEntryDto? dto = null) =>
        Ok(LogEntryDto.From(await _logbook.ValidateAsync(id, User.GetUserId(), dto?.Comment)));

    /// <summary>[Empresa] Rechaza las horas con un comentario obligatorio.</summary>
    [HttpPut("logbook/{id}/reject")]
    [Authorize(Roles = Roles.Empresa)]
    public async Task<ActionResult<LogEntryDto>> Reject(string id, RejectLogEntryDto dto) =>
        Ok(LogEntryDto.From(await _logbook.RejectAsync(id, User.GetUserId(), dto.Comment)));

    /// <summary>[Empresa] Registra la evaluación final (requiere completar las horas validadas).</summary>
    [HttpPut("internships/{internshipId}/final-evaluation")]
    [Authorize(Roles = Roles.Empresa)]
    public async Task<IActionResult> FinalEvaluation(string internshipId, FinalEvaluationDto dto)
    {
        var internship = await _logbook.SetFinalEvaluationAsync(internshipId, User.GetUserId(), dto);
        return Ok(new
        {
            internship.Id,
            internship.FinalEvaluation,
            internship.FinalScore,
            internship.Status,
            internship.UpdatedAt
        });
    }
}
