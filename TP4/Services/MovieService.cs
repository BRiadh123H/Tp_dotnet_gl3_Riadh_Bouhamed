using Microsoft.EntityFrameworkCore;
using TP4.Data;
using TP4.Models;
using TP4.Repositories;

namespace TP4.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movieRepository;
    private readonly IGenericRepository<Genre> _genreRepository;
    private readonly IUnitOfWork<CatalogDbContext> _unitOfWork;

    public MovieService(
        IMovieRepository movieRepository,
        IGenericRepository<Genre> genreRepository,
        IUnitOfWork<CatalogDbContext> unitOfWork)
    {
        _movieRepository = movieRepository;
        _genreRepository = genreRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<MovieSearchResultVm> SearchAsync(
        string? keyword,
        int? genreId,
        bool onlyAvailable,
        int page = 1,
        int pageSize = 5,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Movie> query = _movieRepository.Query().Include(movie => movie.Genre);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var normalizedKeyword = keyword.Trim().ToLower();
            query = query.Where(movie => movie.Name.ToLower().Contains(normalizedKeyword));
        }

        if (genreId.HasValue)
        {
            query = query.Where(movie => movie.GenreId == genreId.Value);
        }

        if (onlyAvailable)
        {
            query = query.Where(movie => movie.IsAvailable);
        }

        return await BuildPagedResultAsync(query, page, pageSize, cancellationToken);
    }

    public Task<MovieSearchResultVm> GetAvailableByGenrePageAsync(
        int genreId,
        int page = 1,
        int pageSize = 5,
        CancellationToken cancellationToken = default)
    {
        var query = _movieRepository.Query()
            .Include(movie => movie.Genre)
            .Where(movie => movie.IsAvailable && movie.GenreId == genreId);
        return BuildPagedResultAsync(query, page, pageSize, cancellationToken, captureSql: true);
    }

    public Task<IReadOnlyList<Movie>> GetByGenreAsync(
        int genreId,
        CancellationToken cancellationToken = default) =>
        _movieRepository.GetByGenreAsync(genreId, cancellationToken);

    public Task<IReadOnlyList<Movie>> GetMoviesByGenreIdAsync(
        int genreId,
        CancellationToken cancellationToken = default) =>
        _movieRepository.GetByGenreAsync(genreId, cancellationToken);

    public async Task<IReadOnlyList<Movie>> GetOrderedByNameAndGenreAsync(
        CancellationToken cancellationToken = default) =>
        await _movieRepository.Query()
            .Include(movie => movie.Genre)
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MovieListItemVm>> GetMovieListAsync(
        CancellationToken cancellationToken = default) =>
        await _movieRepository.Query()
            .Select(movie => new MovieListItemVm
            {
                Id = movie.Id,
                GenreId = movie.GenreId,
                Name = movie.Name,
                GenreName = movie.Genre!.Name,
                IsAvailable = movie.IsAvailable
            })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GenreMovieCountVm>> GetMovieCountByGenreAsync(
        CancellationToken cancellationToken = default) =>
        await _genreRepository.Query()
            .GroupJoin(
                _movieRepository.Query(),
                genre => genre.Id,
                movie => movie.GenreId,
                (genre, movies) => new GenreMovieCountVm
                {
                    GenreId = genre.Id,
                    GenreName = genre.Name,
                    MovieCount = movies.Count()
                })
            .OrderByDescending(item => item.MovieCount)
            .ThenBy(item => item.GenreName)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Movie>> GetAvailableByGenreWithPrematureMaterializationAsync(
        int genreId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _movieRepository.Query()
            .Include(movie => movie.Genre)
            .Where(movie => movie.IsAvailable && movie.GenreId == genreId)
            .OrderBy(movie => movie.Name);
        var movies = await query.ToListAsync(cancellationToken);
        return movies
            .Skip((Math.Max(page, 1) - 1) * Math.Clamp(pageSize, 1, 50))
            .Take(Math.Clamp(pageSize, 1, 50))
            .ToList();
    }

    public async Task<bool> CanDeleteGenreAsync(int genreId, CancellationToken cancellationToken = default)
    {
        var genreExists = await _genreRepository.Query()
            .AnyAsync(genre => genre.Id == genreId, cancellationToken);
        return genreExists && await _movieRepository.Query()
            .AllAsync(movie => movie.GenreId != genreId, cancellationToken);
    }

    public async Task<Movie?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await _movieRepository.Query()
            .Include(movie => movie.Genre)
            .FirstOrDefaultAsync(movie => movie.Id == id, cancellationToken);

    public Task<Movie?> GetTrackedByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _movieRepository.GetTrackedByIdAsync(id, cancellationToken);

    public async Task CreateAsync(Movie movie, CancellationToken cancellationToken = default)
    {
        movie.IsAvailable = true;
        await _movieRepository.AddAsync(movie, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(Movie movie, CancellationToken cancellationToken = default)
    {
        var existing = await _movieRepository.GetTrackedByIdAsync(movie.Id, cancellationToken);
        if (existing == null)
        {
            return false;
        }

        existing.Name = movie.Name;
        existing.GenreId = movie.GenreId;
        _movieRepository.SetOriginalRowVersion(existing, movie.RowVersion);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task DeleteAsync(Movie movie, CancellationToken cancellationToken = default)
    {
        _movieRepository.Remove(movie);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<MovieSearchResultVm> BuildPagedResultAsync(
        IQueryable<Movie> query,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        bool captureSql = false)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var totalCount = await query.CountAsync(cancellationToken);
        var offset = (page - 1) * pageSize;
        var pageQuery = query
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .Skip(offset)
            .Take(pageSize)
            .Select(movie => new MovieListItemVm
            {
                Id = movie.Id,
                GenreId = movie.GenreId,
                Name = movie.Name,
                GenreName = movie.Genre!.Name,
                IsAvailable = movie.IsAvailable
            });

        var generatedSql = captureSql ? pageQuery.ToQueryString() : string.Empty;
        var prematureSql = captureSql
            ? query.OrderBy(movie => movie.Name).ThenBy(movie => movie.Genre!.Name).ToQueryString()
            : string.Empty;
        var movies = await pageQuery.ToListAsync(cancellationToken);
        var genres = await _genreRepository.Query()
            .OrderBy(genre => genre.Name)
            .ToListAsync(cancellationToken);

        return new MovieSearchResultVm
        {
            Movies = movies,
            Genres = genres,
            Page = page,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
            GeneratedSql = generatedSql,
            PrematureMaterializationSql = prematureSql
        };
    }
}
