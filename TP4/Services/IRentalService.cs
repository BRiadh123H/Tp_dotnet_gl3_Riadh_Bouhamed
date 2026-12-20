using TP4.Models;

namespace TP4.Services;

public interface IRentalService
{
    Task<Rental> RentMovieAsync(int movieId, int customerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Customer>> GetCustomersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryAsync(
        int customerId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Rental>> GetLastRentalsAsync(
        int customerId,
        int count,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RentedMovieCountVm>> GetMostRentedMoviesAsync(
        int top,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MovieListItemVm>> GetNeverRentedMoviesAsync(CancellationToken cancellationToken = default);
    Task<double> GetAverageRentalsPerCustomerAsync(CancellationToken cancellationToken = default);
    Task<RentalDetailsVm?> GetRentalDetailsForCustomerAsync(
        int rentalId,
        int customerId,
        CancellationToken cancellationToken = default);
}
