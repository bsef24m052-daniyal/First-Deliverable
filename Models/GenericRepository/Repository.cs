using System.Linq.Expressions;
using Fundwise.Data;
using Microsoft.EntityFrameworkCore;

namespace Fundwise.Models.GenericRepository;

/// <summary>EF Core generic repository. Specialized banking SQL remains in the Dapper repositories.</summary>
public class Repository<T> : IRepository<T> where T : class
{
    private readonly ApplicationDbContext _context;
    private readonly DbSet<T> _set;

    public Repository(ApplicationDbContext context)
    {
        _context = context;
        _set = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(params object[] keyValues) =>
        await _set.FindAsync(keyValues);

    public async Task<IReadOnlyList<T>> GetAllAsync() =>
        await _set.AsNoTracking().ToListAsync();

    public async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate) =>
        await _set.AsNoTracking().Where(predicate).ToListAsync();

    public async Task AddAsync(T entity)
    {
        await _set.AddAsync(entity);
    }

    public void Update(T entity) => _set.Update(entity);

    public void Remove(T entity) => _set.Remove(entity);

    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();
}
