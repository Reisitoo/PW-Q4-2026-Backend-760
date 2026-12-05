using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Extensions;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Models;
using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Controllers;

[ApiController]
[Route("api/companies")]
[Authorize]
public class CompaniesController : ControllerBase
{
    private readonly CompaniesService _companies;
    private readonly PlazasService _plazas;

    public CompaniesController(CompaniesService companies, PlazasService plazas)
    {
        _companies = companies;
        _plazas = plazas;
    }

    [HttpGet]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<List<CompaniesDto>>> List([FromQuery] string? status, [FromQuery] bool? active)
    {
        var list = await _companies.ListAsync(status, active);
        return Ok(list.Select(CompaniesDto.From).ToList());
    }

    [HttpGet("ver-datos")]
    [Authorize(Roles = Roles.Empresa)]
    public async Task<ActionResult<CompaniesDto>> GetMine() =>
        Ok(CompaniesDto.From(await _companies.GetOrThrowAsync(MyCompanyId())));

    [HttpPut("editar-datos")]
    [Authorize(Roles = Roles.Empresa)]
    public async Task<ActionResult<CompaniesDto>> UpdateMine(ActualizarCompaniesDto dto) =>
        Ok(CompaniesDto.From(await _companies.GetOrThrowAsync(MyCompanyId() )));

    [HttpGet("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<CompaniesDto>> Get(string id) =>
        Ok(CompaniesDto.From(await _companies.GetOrThrowAsync(id)));

    [HttpPut("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<CompaniesDto>> Update(string id, ActualizarCompaniesDto dto) =>
        Ok(CompaniesDto.From(await _companies.UpdateAsync(id, dto)));

    [HttpPut("{id}/aprobar")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<CompaniesDto>> Aprobar(string id) =>
        Ok(CompaniesDto.From(await _companies.ReviewAsync(id, CompanyStatus.Aprobada, User.GetUserId())));

    [HttpPut("{id}/rechazar")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<CompaniesDto>> Rechazada(string id) =>
        Ok(CompaniesDto.From(await _companies.ReviewAsync(id, CompanyStatus.Rechazada, User.GetUserId())));

    
    [HttpPut("{id}/desactivar")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<CompaniesDto>> Desactivar(string id)
    {
        var company = await _companies.SetActiveAsync(id, false);
        await _plazas.SuspendPublishedByCompanyAsync(id, User.GetUserId(), "La empresa ha sido desactivada");
        return Ok(CompaniesDto.From(company));
    }

    [HttpPut("{id}/activar")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<CompaniesDto>> Activar(string id) =>
        Ok(CompaniesDto.From(await _companies.SetActiveAsync(id, true)));

    private string MyCompanyId() =>
        User.GetCompanyId() ?? throw AppException.Forbidden("Esta cuenta no pertenece a ninguna empresa asociada");
}

}




    


