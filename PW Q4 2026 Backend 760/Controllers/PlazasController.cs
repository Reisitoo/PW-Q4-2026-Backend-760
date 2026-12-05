using Microsoft.AspNetCore.Mvc;
using PW_Q4_2026_Backend_760.Constants;
using Microsoft.AspNetCore.Authorization;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Services;
using System.Runtime.CompilerServices;

namespace PW_Q4_2026_Backend_760.Controllers;

public class PlazasController : ControllerBase
{
    private const string AdminOrCompany = Roles.Admin + "." + Roles.Empresa;

    private readonly PlazasService _Plazas;

    public PlazasController(PlazasService Plazas)
    {
        _Plazas = Plazas;
    }

    [HttpGet]
    public async Task<ActionResult<List<PlazasDto>>> List([FromQuery] PlazasFiltroDto Filtro) =>
        Ok(await _Plazas.ListAsync(Caller.From(User), Filtro));

    [HttpGet("{id}")]
    public async Task<ActionResult<PlazasDto>> Get(String id) =>
        Ok(await _Plazas.GetAsync(Caller.From(User), id));

    [HttpPost]
    [Authorize(Roles = Roles.Empresa)]
    public async Task<ActionResult<PlazasDto>> Create(PlazasInputDto dto)
    {
        var plazas = await _Plazas.CreateAsync(Caller.From(User), dto);
        return CreatedAtAction(nameof(Get), new { id = plazas.id }, PlazasDto.From(plazas, 0));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = Roles.Admin)]
    [Authorize(Roles = Roles.Empresa)]
    public async Task<ActionResult<PlazasDto>> Update(String id, PlazasInputDto dto) =>
        Ok(PlazasDto.From(await _Plazas.UpdateAsync(Caller.From(User), id, dto)));

    [HttpPut("{id}/publicar")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<PlazasDto>> Publicar(string id) =>
        Ok(PlazasDto.From(await _Plazas.PublicarAsync(Caller.From(User).UserId, id)));

    [HttpPut("{id}/suspender")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<PlazasDto>> Suspender(string id, StatusCommentDto? dto) =>
        Ok(PlazasDto.From(await _Plazas.SuspenderAsync(Caller.From(User).UserId, id, dto?.Comment)));

    [HttpPut("{id}/cerrar")]
    [Authorize(Roles = Roles.Admin)]
    [Authorize(Roles = Roles.Empresa)]
    public async Task<ActionResult<PlazasDto>> Close(string id, StatusCommentDto? dto) =>
        Ok(PlazasDto.From(await _Plazas.CloseAsync(Caller.From(User), id, dto?.Comment)));
    
}

