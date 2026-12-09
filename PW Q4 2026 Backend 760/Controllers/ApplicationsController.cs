using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Controllers;

/// <summary>Postulaciones. El estudiante solo ve las suyas; la empresa solo las de sus plazas.</summary>
[ApiController]
[Route("api/applications")]
[Authorize]
public class ApplicationsController : ControllerBase
{
    // Roles permitidos separados por coma: basta con tener uno de los dos.
    private const string AdminOrCompany = Roles.Admin + "," + Roles.Empresa;

    // Toda la lógica de negocio vive en el servicio; el controlador solo expone HTTP y valida roles.
    private readonly ApplicationsService _applications;

    public ApplicationsController(ApplicationsService applications)
    {
        _applications = applications;
    }

    /// <summary>Postular a una plaza (multipart/form-data: positionId, resume, coverLetter).</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Estudiante)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<ActionResult<ApplicationDto>> Apply([FromForm] ApplyDto dto)
    {
        // Caller.From(User) extrae id, rol y empresa del token JWT.
        var application = await _applications.ApplyAsync(Caller.From(User), dto);
        // Responde 201 Created con la ruta para consultar la postulación.
        return CreatedAtAction(nameof(Get), new { id = application.Id }, application);
    }

    /// <summary>Mis postulaciones y su estado.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = Roles.Estudiante)]
    public async Task<ActionResult<List<ApplicationDto>>> ListMine() =>
        // El servicio filtra por el estudiante del token.
        Ok(await _applications.ListMineAsync(Caller.From(User)));

    /// <summary>Empresa: postulaciones de sus plazas. Administrador: todas. Filtros: positionId, status.</summary>
    [HttpGet]
    [Authorize(Roles = AdminOrCompany)]
    public async Task<ActionResult<List<ApplicationDto>>> List([FromQuery] string? positionId, [FromQuery] string? status) =>
        Ok(await _applications.ListAsync(Caller.From(User), positionId, status));

    [HttpGet("{id}")]
    public async Task<ActionResult<ApplicationDto>> Get(string id) =>
        Ok(await _applications.GetAsync(Caller.From(User), id));

    /// <summary>Descarga el currículum (kind = resume) o la carta de presentación (kind = cover-letter).</summary>
    [HttpGet("{id}/documents/{kind}")]
    public async Task<IActionResult> Document(string id, string kind)
    {
        // Obtiene el archivo desde Storage (con control de acceso por rol).
        var (content, contentType, fileName) = await _applications.GetDocumentAsync(Caller.From(User), id, kind);
        // Devuelve el archivo binario con su tipo y nombre.
        return File(content, contentType, fileName);
    }

    /// <summary>La empresa cambia el estado: Preseleccionada, Entrevista o Rechazada.</summary>
    [HttpPut("{id}/status")]
    [Authorize(Roles = Roles.Empresa)]
    public async Task<ActionResult<ApplicationDto>> ChangeStatus(string id, ChangeApplicationStatusDto dto) =>
        // Cambia el estado, registra el historial y notifica al estudiante.
        Ok(await _applications.ChangeStatusAsync(Caller.From(User), id, dto.Status, dto.Comment));

    /// <summary>La empresa selecciona al candidato y le envía la oferta de práctica.</summary>
    [HttpPost("{id}/offer")]
    [Authorize(Roles = Roles.Empresa)]
    public async Task<ActionResult<ApplicationDto>> SendOffer(string id, SendOfferDto? dto) =>
        // Pasa a Seleccionada, guarda la fecha de la oferta y notifica al estudiante.
        Ok(await _applications.SendOfferAsync(Caller.From(User), id, dto?.Message));
}
