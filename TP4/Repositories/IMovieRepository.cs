using TP4.Models;

namespace TP4.Repositories;

public interface IMovieRepository : IGenericRepository<Movie>
{
    Task<IReadOnlyList<Movie>> GetByGenreAsync(int genreId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Movie>> GetAvailableAsync(CancellationToken cancellationToken = default);
    Task<Movie?> GetTrackedByIdAsync(int movieId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Movie>> GetByIdsAsync(
        IReadOnlyCollection<int> movieIds,
        CancellationToken cancellationToken = default);
    void SetOriginalRowVersion(Movie movie, byte[] rowVersion);
}
