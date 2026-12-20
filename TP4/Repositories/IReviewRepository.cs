using TP4.Models;

namespace TP4.Repositories;

public interface IReviewRepository
{
    Task<List<Review>> GetForMovieAsync(int movieId, CancellationToken cancellationToken = default);
    Task AddAsync(Review review, CancellationToken cancellationToken = default);
}
