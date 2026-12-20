using TP4.Models;

namespace TP4.Services;

public interface IGenreService
{
    Task<IReadOnlyList<Genre>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Genre?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task CreateAsync(Genre genre, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(Genre genre, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
