using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Extensions;
using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Controllers;

[ApiController]
[Route("api/requerimientos-carrera")]
[Authorize]
public class RequerimientosCarreraController : ControllerBase
{
    private readonly RequerimientosCarreraService _Carreras;

    public RequerimientosCarreraController(RequerimientosCarreraService Carreras)
    {
        _Carreras = Carreras;
    }
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<List<RequerimientosCarreraDto>>> List() =>
        Ok((await _Carreras.ListAsync()).Select(RequerimientosCarreraDto.From).ToList());

    [HttpPut]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<RequerimientosCarreraDto>> Set(SetRequerimientosCarreraDto dto) =>
        Ok(RequerimientosCarreraDto.From(await _Carreras.SetAsync(dto.Career, dto.RequiredHours, User.GetUserId())));


}

