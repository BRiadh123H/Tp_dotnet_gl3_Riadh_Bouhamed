namespace TP4.Models;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = null!;
    public IReadOnlyList<Review> Reviews { get; set; } = Array.Empty<Review>();
    public double? AverageRating { get; set; }
    public bool IsReviewStoreAvailable { get; set; } = true;
    public ReviewInputModel NewReview { get; set; } = new();
}
