using Microsoft.EntityFrameworkCore;
using TP4.Data;
using TP4.Models;

namespace TP4.Repositories;

public class MovieRepository : GenericRepository<Movie>, IMovieRepository
{
    public MovieRepository(CatalogDbContext context)
        : base(context)
    {
    }

    public async Task<IReadOnlyList<Movie>> GetByGenreAsync(
        int genreId,
        CancellationToken cancellationToken = default) =>
        await Context.Movies
            .AsNoTracking()
            .Include(movie => movie.Genre)
            .Where(movie => movie.GenreId == genreId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Movie>> GetAvailableAsync(CancellationToken cancellationToken = default) =>
        await Context.Movies
            .AsNoTracking()
            .Include(movie => movie.Genre)
            .Where(movie => movie.IsAvailable)
            .ToListAsync(cancellationToken);

    public Task<Movie?> GetTrackedByIdAsync(int movieId, CancellationToken cancellationToken = default) =>
        Context.Movies
            .Include(movie => movie.Genre)
            .FirstOrDefaultAsync(movie => movie.Id == movieId, cancellationToken);

    public async Task<IReadOnlyList<Movie>> GetByIdsAsync(
        IReadOnlyCollection<int> movieIds,
        CancellationToken cancellationToken = default) =>
        await Context.Movies
            .AsNoTracking()
            .Include(movie => movie.Genre)
            .Where(movie => movieIds.Contains(movie.Id))
            .ToListAsync(cancellationToken);

    public void SetOriginalRowVersion(Movie movie, byte[] rowVersion) =>
        Context.Entry(movie).Property(m => m.RowVersion).OriginalValue = rowVersion;
}
