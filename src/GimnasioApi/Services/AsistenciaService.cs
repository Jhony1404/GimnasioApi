using GimnasioApi.DTOs;
using GimnasioApi.Exceptions;
using GimnasioApi.Mappings;
using GimnasioApi.Models;
using GimnasioApi.Repositories;

namespace GimnasioApi.Services;

public interface IAsistenciaService
{
    Task<AsistenciaDto> CheckInAsync(CheckInDto dto, int userId, bool esAdmin);
    Task<AsistenciaDto> CheckOutAsync(int asistenciaId, CheckOutDto dto, int userId, bool esAdmin);
    Task<List<AsistenciaDto>> BuscarAsync(int? socioId, DateOnly? desde, DateOnly? hasta, int userId, bool esAdmin);
    Task<List<AsistenciaDto>> GetMisAsistenciasAsync(int userId, DateOnly? desde, DateOnly? hasta);
}

public class AsistenciaService : IAsistenciaService
{
    private readonly IAsistenciaRepository _asistencias;
    private readonly ISocioRepository _socios;
    private readonly IMembresiaRepository _membresias;
    private readonly IAccesoService _acceso;

    public AsistenciaService(IAsistenciaRepository asistencias, ISocioRepository socios,
        IMembresiaRepository membresias, IAccesoService acceso)
    {
        _asistencias = asistencias;
        _socios = socios;
        _membresias = membresias;
        _acceso = acceso;
    }

    public async Task<AsistenciaDto> CheckInAsync(CheckInDto dto, int userId, bool esAdmin)
    {
        var socio = await _socios.GetByIdAsync(dto.SocioId)
                    ?? throw new NotFoundException($"No existe el socio con id {dto.SocioId}.");

        await _acceso.VerificarAccesoASocioAsync(socio.SocioId, userId, esAdmin);

        if (!socio.IsActive)
            throw new BusinessRuleException("El socio está inactivo y no puede registrar asistencia.");

        var entrada = dto.FechaHoraEntrada ?? DateTime.Now;
        if (entrada > DateTime.Now.AddMinutes(5))
            throw new BusinessRuleException("La fecha/hora de entrada no puede ser futura.");

        if (!await _membresias.TieneMembresiaVigenteAsync(socio.SocioId, DateOnly.FromDateTime(entrada)))
            throw new BusinessRuleException("El socio no tiene una membresía ACTIVA y vigente para esa fecha.");

        if (await _asistencias.GetAbiertaAsync(socio.SocioId) != null)
            throw new ConflictException("El socio ya tiene una asistencia abierta (sin check-out).");

        var asistencia = new Asistencia
        {
            SocioId = socio.SocioId,
            FechaHoraEntrada = Truncar(entrada),
            Observaciones = dto.Observaciones,
            RegistradaPorUserId = userId
        };

        await _asistencias.AddAsync(asistencia);
        await _asistencias.SaveChangesAsync();

        return (await _asistencias.GetDetalleByIdAsync(asistencia.AsistenciaId))!.ToDto();
    }

    public async Task<AsistenciaDto> CheckOutAsync(int asistenciaId, CheckOutDto dto, int userId, bool esAdmin)
    {
        var asistencia = await _asistencias.GetDetalleByIdAsync(asistenciaId)
                         ?? throw new NotFoundException($"No existe la asistencia con id {asistenciaId}.");

        await _acceso.VerificarAccesoASocioAsync(asistencia.SocioId, userId, esAdmin);

        if (asistencia.FechaHoraSalida.HasValue)
            throw new ConflictException("Esta asistencia ya tiene registrada la salida.");

        var salida = Truncar(dto.FechaHoraSalida ?? DateTime.Now);
        if (salida < asistencia.FechaHoraEntrada)
            throw new BusinessRuleException("La salida no puede ser anterior a la entrada.");

        asistencia.FechaHoraSalida = salida;
        if (!string.IsNullOrWhiteSpace(dto.Observaciones))
            asistencia.Observaciones = dto.Observaciones;

        await _asistencias.SaveChangesAsync();
        return asistencia.ToDto();
    }

    public async Task<List<AsistenciaDto>> BuscarAsync(int? socioId, DateOnly? desde, DateOnly? hasta, int userId, bool esAdmin)
    {
        ValidarRango(desde, hasta);
        IReadOnlyCollection<int>? permitidos = null;

        if (!esAdmin)
        {
            // ENTRENADOR: solo asistencias de sus socios asignados.
            var entrenador = await _acceso.GetEntrenadorActualAsync(userId);
            permitidos = (await _socios.GetByEntrenadorAsync(entrenador.EntrenadorId)).Select(s => s.SocioId).ToList();

            if (socioId.HasValue && !permitidos.Contains(socioId.Value))
                throw new ForbiddenException($"El socio {socioId} no está asignado a este entrenador.");
        }

        var lista = await _asistencias.BuscarAsync(socioId, permitidos, ADesde(desde), AHasta(hasta));
        return lista.Select(a => a.ToDto()).ToList();
    }

    public async Task<List<AsistenciaDto>> GetMisAsistenciasAsync(int userId, DateOnly? desde, DateOnly? hasta)
    {
        ValidarRango(desde, hasta);
        var socio = await _acceso.GetSocioActualAsync(userId);
        var lista = await _asistencias.BuscarAsync(socio.SocioId, null, ADesde(desde), AHasta(hasta));
        return lista.Select(a => a.ToDto()).ToList();
    }

    private static DateTime? ADesde(DateOnly? d) => d?.ToDateTime(TimeOnly.MinValue);
    private static DateTime? AHasta(DateOnly? h) => h?.AddDays(1).ToDateTime(TimeOnly.MinValue);

    private static void ValidarRango(DateOnly? desde, DateOnly? hasta)
    {
        if (desde.HasValue && hasta.HasValue && desde > hasta)
            throw new BusinessRuleException("'desde' no puede ser mayor que 'hasta'.");
    }

    /// <summary>La columna es DATETIME2(0): se quitan fracciones de segundo.</summary>
    private static DateTime Truncar(DateTime dt) =>
        new(dt.Year, dt.Month, dt.Day, dt.Hour, dt.Minute, dt.Second, dt.Kind);
}
