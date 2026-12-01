using GimnasioApi.Data;
using GimnasioApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Repositories;

public interface IRutinaRepository : IRepository<Rutina>
{
    Task<Rutina?> GetDetalleByIdAsync(int rutinaId);
    Task<List<Rutina>> GetBySocioAsync(int socioId);
    Task<Rutina?> GetActivaBySocioAsync(int socioId);
    Task DesactivarRutinasActivasAsync(int socioId);
}

public class RutinaRepository : Repository<Rutina>, IRutinaRepository
{
    public RutinaRepository(GimnasioDbContext context) : base(context) { }

    private IQueryable<Rutina> Detalle() => _dbSet
        .Include(r => r.Socio).ThenInclude(s => s.User)
        .Include(r => r.Entrenador).ThenInclude(e => e!.User)
        .Include(r => r.RutinaEjercicios).ThenInclude(re => re.Ejercicio);

    public async Task<Rutina?> GetDetalleByIdAsync(int rutinaId) =>
        await Detalle().AsNoTracking().FirstOrDefaultAsync(r => r.RutinaId == rutinaId);

    public async Task<List<Rutina>> GetBySocioAsync(int socioId) =>
        await Detalle().AsNoTracking()
            .Where(r => r.SocioId == socioId)
            .OrderByDescending(r => r.Activa)
            .ThenByDescending(r => r.FechaInicio)
            .ThenByDescending(r => r.RutinaId)
            .ToListAsync();

    public async Task<Rutina?> GetActivaBySocioAsync(int socioId) =>
        await Detalle().AsNoTracking()
            .Where(r => r.SocioId == socioId && r.Activa)
            .OrderByDescending(r => r.FechaInicio)
            .ThenByDescending(r => r.RutinaId)
            .FirstOrDefaultAsync();

    public async Task DesactivarRutinasActivasAsync(int socioId)
    {
        var activas = await _dbSet.Where(r => r.SocioId == socioId && r.Activa).ToListAsync();
        foreach (var r in activas)
            r.Activa = false;
    }
}
