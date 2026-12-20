using Microsoft.EntityFrameworkCore;
using TP4.Data;
using TP4.Models;
using TP4.Repositories;

namespace TP4.Services;

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre> _genreRepository;
    private readonly IUnitOfWork<CatalogDbContext> _unitOfWork;
    private readonly IMovieService _movieService;

    public GenreService(
        IGenericRepository<Genre> genreRepository,
        IUnitOfWork<CatalogDbContext> unitOfWork,
        IMovieService movieService)
    {
        _genreRepository = genreRepository;
        _unitOfWork = unitOfWork;
        _movieService = movieService;
    }

    public async Task<IReadOnlyList<Genre>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _genreRepository.Query()
            .OrderBy(genre => genre.Name)
            .ToListAsync(cancellationToken);

    public Task<Genre?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _genreRepository.GetByIdAsync(id, cancellationToken);

    public async Task CreateAsync(Genre genre, CancellationToken cancellationToken = default)
    {
        await _genreRepository.AddAsync(genre, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(Genre genre, CancellationToken cancellationToken = default)
    {
        var existingGenre = await _genreRepository.GetByIdAsync(genre.Id, cancellationToken);
        if (existingGenre == null)
        {
            return false;
        }

        existingGenre.Name = genre.Name;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var genre = await _genreRepository.GetByIdAsync(id, cancellationToken);
        if (genre == null || !await _movieService.CanDeleteGenreAsync(id, cancellationToken))
        {
            return false;
        }

        _genreRepository.Remove(genre);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
