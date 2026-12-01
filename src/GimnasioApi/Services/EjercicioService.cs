using GimnasioApi.DTOs;
using GimnasioApi.Exceptions;
using GimnasioApi.Mappings;
using GimnasioApi.Models;
using GimnasioApi.Repositories;
using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Services;

public interface IEjercicioService
{
    Task<List<EjercicioDto>> GetAllAsync(string? grupoMuscular);
    Task<EjercicioDto> GetByIdAsync(int ejercicioId);
    Task<EjercicioDto> CreateAsync(EjercicioCreateDto dto);
}

public class EjercicioService : IEjercicioService
{
    private readonly IRepository<Ejercicio> _ejercicios;

    public EjercicioService(IRepository<Ejercicio> ejercicios)
    {
        _ejercicios = ejercicios;
    }

    public async Task<List<EjercicioDto>> GetAllAsync(string? grupoMuscular)
    {
        var q = _ejercicios.Query().AsNoTracking().Where(e => e.IsActive);
        if (!string.IsNullOrWhiteSpace(grupoMuscular))
            q = q.Where(e => e.GrupoMuscular == grupoMuscular.Trim());
        return await q.OrderBy(e => e.Nombre).Select(e => e.ToDto()).ToListAsync();
    }

    public async Task<EjercicioDto> GetByIdAsync(int ejercicioId)
    {
        var e = await _ejercicios.GetByIdAsync(ejercicioId)
                ?? throw new NotFoundException($"No existe el ejercicio con id {ejercicioId}.");
        return e.ToDto();
    }

    public async Task<EjercicioDto> CreateAsync(EjercicioCreateDto dto)
    {
        var nombre = dto.Nombre.Trim();
        if (await _ejercicios.Query().AnyAsync(e => e.Nombre == nombre))
            throw new ConflictException($"Ya existe un ejercicio llamado '{nombre}'.");

        var ejercicio = new Ejercicio
        {
            Nombre = nombre,
            Descripcion = dto.Descripcion,
            GrupoMuscular = dto.GrupoMuscular,
            IsActive = true
        };
        await _ejercicios.AddAsync(ejercicio);
        await _ejercicios.SaveChangesAsync();
        return ejercicio.ToDto();
    }
}
