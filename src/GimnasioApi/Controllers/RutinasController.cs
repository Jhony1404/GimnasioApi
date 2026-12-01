using GimnasioApi.DTOs;
using GimnasioApi.Security;
using GimnasioApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GimnasioApi.Controllers;

/// <summary>Planes de entrenamiento. ADMIN y ENTRENADOR (este último solo para sus socios).</summary>
[ApiController]
[Route("api/rutinas")]
[Authorize(Roles = Roles.AdminOEntrenador)]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
public class RutinasController : ControllerBase
{
    private readonly IRutinaService _rutinas;

    public RutinasController(IRutinaService rutinas)
    {
        _rutinas = rutinas;
    }

    /// <summary>Crea una rutina con sus ejercicios. Reemplaza el plan activo anterior del socio.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(RutinaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RutinaDto>> Create([FromBody] RutinaCreateDto dto)
    {
        var rutina = await _rutinas.CreateAsync(dto, User.GetUserId(), User.EsAdmin());
        return CreatedAtAction(nameof(GetById), new { id = rutina.RutinaId }, rutina);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RutinaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RutinaDto>> GetById(int id) =>
        Ok(await _rutinas.GetByIdAsync(id, User.GetUserId(), User.EsAdmin()));

    /// <summary>Historial de rutinas de un socio.</summary>
    [HttpGet("socio/{socioId:int}")]
    [ProducesResponseType(typeof(List<RutinaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RutinaDto>>> GetBySocio(int socioId) =>
        Ok(await _rutinas.GetBySocioAsync(socioId, User.GetUserId(), User.EsAdmin()));
}
