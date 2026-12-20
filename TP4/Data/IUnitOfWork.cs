using Microsoft.EntityFrameworkCore;

namespace TP4.Data;

public interface IUnitOfWork<TContext> where TContext : DbContext
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
