using TP4.Models;
using TP4.Repositories;

namespace TP4.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviewRepository;

    public ReviewService(IReviewRepository reviewRepository)
    {
        _reviewRepository = reviewRepository;
    }

    public Task<List<Review>> GetForMovieAsync(int movieId, CancellationToken cancellationToken = default) =>
        _reviewRepository.GetForMovieAsync(movieId, cancellationToken);

    public Task AddAsync(Review review, CancellationToken cancellationToken = default) =>
        _reviewRepository.AddAsync(review, cancellationToken);
}
