using MongoDB.Driver;
using TP4.Models;

namespace TP4.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewRepository(IMongoDatabase database, IConfiguration configuration)
    {
        var collectionName = configuration["MongoDb:ReviewsCollection"]
            ?? throw new InvalidOperationException("La collection MongoDb:ReviewsCollection n'est pas configurée.");
        _reviews = database.GetCollection<Review>(collectionName);
    }

    public Task<List<Review>> GetForMovieAsync(int movieId, CancellationToken cancellationToken = default) =>
        _reviews.Find(review => review.MovieId == movieId)
            .SortByDescending(review => review.Id)
            .ToListAsync(cancellationToken);

    public Task AddAsync(Review review, CancellationToken cancellationToken = default) =>
        _reviews.InsertOneAsync(review, cancellationToken: cancellationToken);
}
