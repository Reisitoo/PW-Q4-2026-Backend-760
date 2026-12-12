using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Services;

namespace PW_Q4_2026_Backend_760.Controllers;

/// <summary>Aceptación de ofertas y prácticas. El estudiante solo ve las suyas; la empresa solo las de sus plazas.</summary>
[ApiController]
[Route("api/internships")]
[Authorize]
public class InternshipsController : ControllerBase
{
    // Roles permitidos separados por coma: basta con tener uno de los dos.
    private const string AdminOrCompany = Roles.Admin + "," + Roles.Empresa;

    // Toda la lógica de negocio vive en el servicio; el controlador solo expone HTTP y valida roles.
    private readonly InternshipsService _internships;

    public InternshipsController(InternshipsService internships)
    {
        _internships = internships;
    }

    /// <summary>El estudiante acepta la oferta de una postulación (crea la práctica en curso).</summary>
    [HttpPost("offers/{applicationId}/accept")]
    [Authorize(Roles = Roles.Estudiante)]
    public async Task<ActionResult<InternshipDto>> AcceptOffer(string applicationId)
    {
        // Caller.From(User) extrae id, rol y empresa del token JWT.
        var internship = await _internships.AcceptOfferAsync(Caller.From(User), applicationId);
        // 201 Created con la ruta para consultar la práctica.
        return CreatedAtAction(nameof(Get), new { id = internship.Id }, internship);
    }

    /// <summary>El estudiante rechaza la oferta de una postulación.</summary>
    [HttpPost("offers/{applicationId}/decline")]
    [Authorize(Roles = Roles.Estudiante)]
    public async Task<ActionResult<ApplicationDto>> DeclineOffer(string applicationId, DeclineOfferDto? dto) =>
        Ok(await _internships.DeclineOfferAsync(Caller.From(User), applicationId, dto?.Comment));

    /// <summary>Mis prácticas.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = Roles.Estudiante)]
    public async Task<ActionResult<List<InternshipDto>>> ListMine() =>
        Ok(await _internships.ListMineAsync(Caller.From(User)));

    /// <summary>Empresa: prácticas de sus plazas. Administrador: todas. Filtro opcional: status.</summary>
    [HttpGet]
    [Authorize(Roles = AdminOrCompany)]
    public async Task<ActionResult<List<InternshipDto>>> List([FromQuery] string? status) =>
        Ok(await _internships.ListAsync(Caller.From(User), status));

    /// <summary>Detalle con historial y horas validadas.</summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<InternshipDto>> Get(string id) =>
        Ok(await _internships.GetAsync(Caller.From(User), id));

    /// <summary>La empresa registra la evaluación final (texto y calificación de 0 a 100).</summary>
    [HttpPut("{id}/evaluation")]
    [Authorize(Roles = Roles.Empresa)]
    public async Task<ActionResult<InternshipDto>> RegisterEvaluation(string id, RegisterEvaluationDto dto) =>
        Ok(await _internships.RegisterEvaluationAsync(Caller.From(User), id, dto.Evaluation, dto.Score!.Value));

    /// <summary>La coordinación cierra la práctica y emite la constancia en Storage.</summary>
    [HttpPost("{id}/close")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<InternshipDto>> Close(string id) =>
        Ok(await _internships.CloseAsync(Caller.From(User), id));

    /// <summary>Descarga la constancia de finalización (PDF).</summary>
    [HttpGet("{id}/certificate")]
    public async Task<IActionResult> Certificate(string id)
    {
        var (content, contentType, fileName) = await _internships.GetCertificateAsync(Caller.From(User), id);
        // Devuelve el archivo binario con su tipo y nombre.
        return File(content, contentType, fileName);
    }
}
