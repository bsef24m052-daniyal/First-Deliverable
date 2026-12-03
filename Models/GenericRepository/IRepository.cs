using System.Linq.Expressions;

namespace Fundwise.Models.GenericRepository;

/// <summary>Generic EF Core CRUD contract for entities that do not need specialized SQL.</summary>
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(params object[] keyValues);
    Task<IReadOnlyList<T>> GetAllAsync();
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
    Task<int> SaveChangesAsync();
}
