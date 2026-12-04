using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Extensions;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Controllers;

/// <summary>Gestión de usuarios por la coordinación. Nada se elimina: se desactiva para conservar el historial.</summary>
[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.Admin)]
public class UsersController : ControllerBase
{
    private readonly UserService _users;

    public UsersController(UserService users)
    {
        _users = users;
    }

    /// <summary>Lista usuarios. Filtros opcionales: role, enabled (habilitado para práctica), active.</summary>
    [HttpGet]
    public async Task<ActionResult<List<UserDto>>> List([FromQuery] string? role, [FromQuery] bool? enabled, [FromQuery] bool? active)
    {
        var list = await _users.ListAsync(role, enabled, active);
        return Ok(list.Select(UserDto.From).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UserDto>> Get(string id) =>
        Ok(UserDto.From(await _users.GetOrThrowAsync(id)));

    [HttpPut("{id}")]
    public async Task<ActionResult<UserDto>> Update(string id, UpdateUserDto dto)
    {
        var user = await _users.GetOrThrowAsync(id);

        if (!string.IsNullOrWhiteSpace(dto.FullName)) user.FullName = dto.FullName.Trim();
        if (dto.Career is not null) user.Career = string.IsNullOrWhiteSpace(dto.Career) ? null : dto.Career.Trim();
        if (dto.AccountNumber is not null) user.AccountNumber = string.IsNullOrWhiteSpace(dto.AccountNumber) ? null : dto.AccountNumber.Trim();

        await _users.SaveAsync(user);
        return Ok(UserDto.From(user));
    }

    /// <summary>Habilita a un estudiante apto para postular (carrera, número de cuenta y requisitos cumplidos).</summary>
    [HttpPut("{id}/enable")]
    public async Task<ActionResult<UserDto>> Enable(string id, EnableStudentDto dto)
    {
        var user = await _users.GetOrThrowAsync(id);

        if (user.Role != Roles.Estudiante)
            throw AppException.BadRequest("Solo se puede habilitar a usuarios con rol Estudiante.");
        if (!dto.RequirementsMet)
            throw AppException.BadRequest("El estudiante debe cumplir los requisitos para ser habilitado.");

        user.Career = dto.Career.Trim();
        user.AccountNumber = dto.AccountNumber.Trim();
        user.RequirementsMet = true;
        user.IsEnabledForInternship = true;

        await _users.SaveAsync(user);
        return Ok(UserDto.From(user));
    }

    /// <summary>Quita la habilitación para postular.</summary>
    [HttpPut("{id}/disable")]
    public async Task<ActionResult<UserDto>> Disable(string id)
    {
        var user = await _users.GetOrThrowAsync(id);
        user.IsEnabledForInternship = false;

        await _users.SaveAsync(user);
        return Ok(UserDto.From(user));
    }

    [HttpPut("{id}/deactivate")]
    public async Task<ActionResult<UserDto>> Deactivate(string id)
    {
        if (id == User.GetUserId())
            throw AppException.BadRequest("No puede desactivar su propia cuenta.");

        var user = await _users.GetOrThrowAsync(id);
        user.IsActive = false;

        await _users.SaveAsync(user);
        return Ok(UserDto.From(user));
    }

    [HttpPut("{id}/activate")]
    public async Task<ActionResult<UserDto>> Activate(string id)
    {
        var user = await _users.GetOrThrowAsync(id);
        user.IsActive = true;

        await _users.SaveAsync(user);
        return Ok(UserDto.From(user));
    }
}
