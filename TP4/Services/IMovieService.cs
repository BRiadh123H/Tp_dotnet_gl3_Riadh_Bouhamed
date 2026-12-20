using TP4.Models;

namespace TP4.Services;

public interface IMovieService
{
    Task<MovieSearchResultVm> SearchAsync(
        string? keyword,
        int? genreId,
        bool onlyAvailable,
        int page = 1,
        int pageSize = 5,
        CancellationToken cancellationToken = default);
    Task<MovieSearchResultVm> GetAvailableByGenrePageAsync(
        int genreId,
        int page = 1,
        int pageSize = 5,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Movie>> GetByGenreAsync(int genreId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Movie>> GetMoviesByGenreIdAsync(int genreId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Movie>> GetOrderedByNameAndGenreAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MovieListItemVm>> GetMovieListAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GenreMovieCountVm>> GetMovieCountByGenreAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Movie>> GetAvailableByGenreWithPrematureMaterializationAsync(
        int genreId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<bool> CanDeleteGenreAsync(int genreId, CancellationToken cancellationToken = default);
    Task<Movie?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Movie?> GetTrackedByIdAsync(int id, CancellationToken cancellationToken = default);
    Task CreateAsync(Movie movie, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(Movie movie, CancellationToken cancellationToken = default);
    Task DeleteAsync(Movie movie, CancellationToken cancellationToken = default);
}
