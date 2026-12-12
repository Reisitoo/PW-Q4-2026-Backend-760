using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Controllers;

[ApiController]
[Route("api/reportes")]
[Authorize(Roles = Roles.Admin)]

public class ReportesController : ControllerBase
{
    private readonly ReportesService _Reportes;

    public ReportesController(ReportesService reportes)
    {
        _Reportes = reportes;
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardDto>> Dashboard([FromQuery] ReportesFiltroDto Filtro) =>
        Ok(await _Reportes.GetDashboardAsync(Filtro));

    [HttpGet("Summary")]
    public async Task<ActionResult<ReportSummaryDto>> Summary([FromQuery] ReportesFiltroDto Filtro) =>
        Ok(await _Reportes.GetSummaryAsync(Filtro));
    [HttpGet("Posiciones-Carrera")]
    public async Task<ActionResult<List<CareerPositionsDto>>> PosicionesCarrera([FromQuery] ReportesFiltroDto Filtro) =>
        Ok(await _Reportes.GetPositionsByCareerAsync(Filtro));
    [HttpGet("Colocacion-Carrera")]
    public async Task<ActionResult<List<CareerPlacementDto>>> ColocacionCarrera([FromQuery] ReportesFiltroDto Filtro) =>
        Ok(await _Reportes.GetPlacementByCareerAsync(Filtro));
    [HttpGet("Estado-Estudiantes")]
    public async Task<ActionResult<List<CountItemDto>>> EstadoEstudiantes([FromQuery] ReportesFiltroDto Filtro) =>
        Ok(await _Reportes.GetStudentsByStatusAsync(Filtro));
    [HttpGet("Estado-Aplicacion")]
    public async Task<ActionResult<List<CountItemDto>>> EstadoAplicacion([FromQuery] ReportesFiltroDto Filtro) =>
        Ok(await _Reportes.GetApplicationsByStatusAsync(Filtro));
    [HttpGet("Actualidad")]
    public async Task<ActionResult<TrendsDto>> Actualidad([FromQuery] ReportesFiltroDto Filtro, [FromQuery] string? Semanal) =>
        Ok(await _Reportes.GetTrendsAsync(Filtro, Semanal));
    [HttpGet("Colocacion")]
    public async Task<ActionResult<List<PlacementRowDto>>> ColocacionFila([FromQuery] ReportesFiltroDto Filtro) =>
        Ok(await _Reportes.GetPlacementsAsync(Filtro));
}




