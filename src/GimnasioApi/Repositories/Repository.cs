using GimnasioApi.Data;
using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Repositories;

/// <summary>Repositorio genérico sobre EF Core.</summary>
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id);
    Task<List<T>> GetAllAsync();
    IQueryable<T> Query();
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
    Task<int> SaveChangesAsync();
}

public class Repository<T> : IRepository<T> where T : class
{
    protected readonly GimnasioDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public Repository(GimnasioDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(int id) => await _dbSet.FindAsync(id);

    public virtual async Task<List<T>> GetAllAsync() => await _dbSet.AsNoTracking().ToListAsync();

    public IQueryable<T> Query() => _dbSet.AsQueryable();

    public virtual async Task AddAsync(T entity) => await _dbSet.AddAsync(entity);

    public virtual void Update(T entity) => _dbSet.Update(entity);

    public virtual void Remove(T entity) => _dbSet.Remove(entity);

    /// <summary>Todos los repositorios comparten el mismo DbContext (scoped), por lo que
    /// un único SaveChanges confirma en una sola transacción todo lo pendiente.</summary>
    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();
}
