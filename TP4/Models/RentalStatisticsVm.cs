namespace TP4.Models;

public class RentalStatisticsVm
{
    public IReadOnlyList<RentedMovieCountVm> MostRentedMovies { get; set; } = Array.Empty<RentedMovieCountVm>();
    public IReadOnlyList<MovieListItemVm> NeverRentedMovies { get; set; } = Array.Empty<MovieListItemVm>();
    public double AverageRentalsPerCustomer { get; set; }
}
