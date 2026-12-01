using GimnasioApi.Exceptions;
using GimnasioApi.Models;
using GimnasioApi.Repositories;

namespace GimnasioApi.Services;

/// <summary>
/// Reglas de autorización a nivel de datos (además de los roles del JWT):
/// un ENTRENADOR solo opera sobre sus socios asignados y un SOCIO solo ve lo suyo.
/// </summary>
public interface IAccesoService
{
    Task<Entrenadore> GetEntrenadorActualAsync(int userId);
    Task<Socio> GetSocioActualAsync(int userId);
    Task VerificarAccesoASocioAsync(int socioId, int userId, bool esAdmin);
}

public class AccesoService : IAccesoService
{
    private readonly IEntrenadorRepository _entrenadores;
    private readonly ISocioRepository _socios;

    public AccesoService(IEntrenadorRepository entrenadores, ISocioRepository socios)
    {
        _entrenadores = entrenadores;
        _socios = socios;
    }

    public async Task<Entrenadore> GetEntrenadorActualAsync(int userId)
    {
        var entrenador = await _entrenadores.GetByUserIdAsync(userId)
                         ?? throw new ForbiddenException("El usuario autenticado no tiene perfil de entrenador.");
        if (!entrenador.IsActive)
            throw new ForbiddenException("El perfil de entrenador está inactivo.");
        return entrenador;
    }

    public async Task<Socio> GetSocioActualAsync(int userId)
    {
        var socio = await _socios.GetDetalleByUserIdAsync(userId)
                    ?? throw new ForbiddenException("El usuario autenticado no tiene perfil de socio.");
        return socio;
    }

    public async Task VerificarAccesoASocioAsync(int socioId, int userId, bool esAdmin)
    {
        if (esAdmin) return;

        var entrenador = await GetEntrenadorActualAsync(userId);
        if (!await _socios.EstaAsignadoAsync(socioId, entrenador.EntrenadorId))
            throw new ForbiddenException($"El socio {socioId} no está asignado a este entrenador.");
    }
}
