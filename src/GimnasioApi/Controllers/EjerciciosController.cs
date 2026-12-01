using GimnasioApi.DTOs;
using GimnasioApi.Security;
using GimnasioApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GimnasioApi.Controllers;

/// <summary>Catálogo de ejercicios.</summary>
[ApiController]
[Route("api/ejercicios")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public class EjerciciosController : ControllerBase
{
    private readonly IEjercicioService _ejercicios;

    public EjerciciosController(IEjercicioService ejercicios)
    {
        _ejercicios = ejercicios;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<EjercicioDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<EjercicioDto>>> GetAll([FromQuery] string? grupoMuscular) =>
        Ok(await _ejercicios.GetAllAsync(grupoMuscular));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EjercicioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EjercicioDto>> GetById(int id) =>
        Ok(await _ejercicios.GetByIdAsync(id));

    [HttpPost]
    [Authorize(Roles = Roles.AdminOEntrenador)]
    [ProducesResponseType(typeof(EjercicioDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EjercicioDto>> Create([FromBody] EjercicioCreateDto dto)
    {
        var creado = await _ejercicios.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = creado.EjercicioId }, creado);
    }
}
