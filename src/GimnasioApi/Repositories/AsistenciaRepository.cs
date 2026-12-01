using GimnasioApi.Data;
using GimnasioApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Repositories;

public interface IAsistenciaRepository : IRepository<Asistencia>
{
    Task<List<Asistencia>> BuscarAsync(int? socioId, IReadOnlyCollection<int>? socioIdsPermitidos, DateTime? desde, DateTime? hastaExclusivo);
    Task<Asistencia?> GetDetalleByIdAsync(int asistenciaId);
    Task<Asistencia?> GetAbiertaAsync(int socioId);
}

public class AsistenciaRepository : Repository<Asistencia>, IAsistenciaRepository
{
    public AsistenciaRepository(GimnasioDbContext context) : base(context) { }

    private IQueryable<Asistencia> Detalle() => _dbSet
        .Include(a => a.Socio).ThenInclude(s => s.User)
        .Include(a => a.RegistradaPorUser);

    public async Task<List<Asistencia>> BuscarAsync(int? socioId, IReadOnlyCollection<int>? socioIdsPermitidos,
        DateTime? desde, DateTime? hastaExclusivo)
    {
        IQueryable<Asistencia> q = Detalle().AsNoTracking();

        if (socioId.HasValue)
            q = q.Where(a => a.SocioId == socioId.Value);
        if (socioIdsPermitidos != null)
            q = q.Where(a => socioIdsPermitidos.Contains(a.SocioId));
        if (desde.HasValue)
            q = q.Where(a => a.FechaHoraEntrada >= desde.Value);
        if (hastaExclusivo.HasValue)
            q = q.Where(a => a.FechaHoraEntrada < hastaExclusivo.Value);

        return await q.OrderByDescending(a => a.FechaHoraEntrada).ToListAsync();
    }

    public async Task<Asistencia?> GetDetalleByIdAsync(int asistenciaId) =>
        await Detalle().FirstOrDefaultAsync(a => a.AsistenciaId == asistenciaId);

    public async Task<Asistencia?> GetAbiertaAsync(int socioId) =>
        await _dbSet.FirstOrDefaultAsync(a => a.SocioId == socioId && a.FechaHoraSalida == null);
}
