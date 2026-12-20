using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using TP4.Data;

namespace TP4.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly CatalogDbContext Context;
    protected readonly DbSet<T> Entities;

    public GenericRepository(CatalogDbContext context)
    {
        Context = context;
        Entities = context.Set<T>();
    }

    public IQueryable<T> Query() => Entities.AsNoTracking();

    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await Query().ToListAsync(cancellationToken);

    public async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default) =>
        await Entities.FindAsync(new[] { id }, cancellationToken);

    public async Task<IReadOnlyList<T>> FindAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken = default) =>
        await Query().Where(predicate).ToListAsync(cancellationToken);

    public async Task AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        await Entities.AddAsync(entity, cancellationToken);
    }

    public void Update(T entity) => Entities.Update(entity);

    public void Remove(T entity) => Entities.Remove(entity);
}
