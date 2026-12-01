using GimnasioApi.DTOs;
using GimnasioApi.Models;
using GimnasioApi.Security;

namespace GimnasioApi.Mappings;

/// <summary>Conversión manual Entidad → DTO (evita exponer entidades y ciclos JSON).</summary>
public static class MappingExtensions
{
    private static DateOnly Hoy => DateOnly.FromDateTime(DateTime.Today);

    public static SocioDto ToDto(this Socio s)
    {
        var actual = s.SocioMembresia
            .Where(m => m.Estado == EstadosMembresia.Activa && m.FechaFin >= Hoy && m.FechaInicio <= Hoy)
            .OrderByDescending(m => m.FechaFin)
            .FirstOrDefault();

        return new SocioDto
        {
            SocioId = s.SocioId,
            UserId = s.UserId,
            UserName = s.User?.UserName ?? string.Empty,
            Email = s.User?.Email ?? string.Empty,
            PhoneNumber = s.User?.PhoneNumber,
            FechaNacimiento = s.FechaNacimiento,
            Genero = s.Genero,
            AlturaCm = s.AlturaCm,
            PesoKg = s.PesoKg,
            EmergenciaNombre = s.EmergenciaNombre,
            EmergenciaTelefono = s.EmergenciaTelefono,
            FechaRegistro = s.FechaRegistro,
            IsActive = s.IsActive,
            MembresiaActual = actual?.Membresia?.Nombre,
            MembresiaVence = actual?.FechaFin
        };
    }

    public static EntrenadorDto ToDto(this Entrenadore e) => new()
    {
        EntrenadorId = e.EntrenadorId,
        UserId = e.UserId,
        UserName = e.User?.UserName ?? string.Empty,
        Email = e.User?.Email ?? string.Empty,
        PhoneNumber = e.User?.PhoneNumber,
        Especialidad = e.Especialidad,
        Certificaciones = e.Certificaciones,
        FechaIngreso = e.FechaIngreso,
        IsActive = e.IsActive,
        SociosAsignados = e.SocioEntrenadors.Count(se => se.Activo)
    };

    public static AsignacionDto ToDto(this SocioEntrenador se) => new()
    {
        SocioId = se.SocioId,
        EntrenadorId = se.EntrenadorId,
        FechaAsignacion = se.FechaAsignacion,
        Activo = se.Activo
    };

    public static MembresiaDto ToDto(this Membresia m) => new()
    {
        MembresiaId = m.MembresiaId,
        Nombre = m.Nombre,
        Descripcion = m.Descripcion,
        DuracionDias = m.DuracionDias,
        Precio = m.Precio,
        EsRenovable = m.EsRenovable,
        IsActive = m.IsActive,
        CreatedAt = m.CreatedAt
    };

    public static SocioMembresiaDto ToDto(this SocioMembresium sm)
    {
        var vigente = sm.Estado == EstadosMembresia.Activa && sm.FechaInicio <= Hoy && sm.FechaFin >= Hoy;
        return new SocioMembresiaDto
        {
            SocioMembresiaId = sm.SocioMembresiaId,
            SocioId = sm.SocioId,
            MembresiaId = sm.MembresiaId,
            Membresia = sm.Membresia?.Nombre ?? string.Empty,
            FechaInicio = sm.FechaInicio,
            FechaFin = sm.FechaFin,
            Estado = sm.Estado,
            Vigente = vigente,
            DiasRestantes = vigente ? sm.FechaFin.DayNumber - Hoy.DayNumber : 0,
            MontoPagado = sm.MontoPagado,
            Notas = sm.Notas,
            CreatedAt = sm.CreatedAt
        };
    }

    public static AsistenciaDto ToDto(this Asistencia a) => new()
    {
        AsistenciaId = a.AsistenciaId,
        SocioId = a.SocioId,
        SocioUserName = a.Socio?.User?.UserName ?? string.Empty,
        FechaHoraEntrada = a.FechaHoraEntrada,
        FechaHoraSalida = a.FechaHoraSalida,
        DuracionMinutos = a.FechaHoraSalida.HasValue
            ? (int)(a.FechaHoraSalida.Value - a.FechaHoraEntrada).TotalMinutes
            : null,
        EnCurso = !a.FechaHoraSalida.HasValue,
        Observaciones = a.Observaciones,
        RegistradaPorUserId = a.RegistradaPorUserId,
        RegistradaPor = a.RegistradaPorUser?.UserName
    };

    public static EjercicioDto ToDto(this Ejercicio e) => new()
    {
        EjercicioId = e.EjercicioId,
        Nombre = e.Nombre,
        Descripcion = e.Descripcion,
        GrupoMuscular = e.GrupoMuscular,
        IsActive = e.IsActive
    };

    public static RutinaDto ToDto(this Rutina r) => new()
    {
        RutinaId = r.RutinaId,
        SocioId = r.SocioId,
        SocioUserName = r.Socio?.User?.UserName ?? string.Empty,
        EntrenadorId = r.EntrenadorId,
        EntrenadorUserName = r.Entrenador?.User?.UserName,
        Nombre = r.Nombre,
        Objetivo = r.Objetivo,
        FechaInicio = r.FechaInicio,
        FechaFin = r.FechaFin,
        Activa = r.Activa,
        CreatedAt = r.CreatedAt,
        Ejercicios = r.RutinaEjercicios
            .OrderBy(re => re.Orden)
            .Select(re => new RutinaEjercicioDto
            {
                EjercicioId = re.EjercicioId,
                Ejercicio = re.Ejercicio?.Nombre ?? string.Empty,
                GrupoMuscular = re.Ejercicio?.GrupoMuscular,
                Orden = re.Orden,
                Series = re.Series,
                Repeticiones = re.Repeticiones,
                PesoObjetivoKg = re.PesoObjetivoKg,
                DuracionSegundos = re.DuracionSegundos,
                DescansoSegundos = re.DescansoSegundos,
                Notas = re.Notas
            })
            .ToList()
    };
}
