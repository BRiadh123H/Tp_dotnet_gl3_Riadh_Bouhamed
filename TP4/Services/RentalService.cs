using Microsoft.EntityFrameworkCore;
using TP4.Data;
using TP4.Models;
using TP4.Repositories;

namespace TP4.Services;

public class RentalService : IRentalService
{
    private readonly IMovieRepository _movieRepository;
    private readonly IRentalRepository _rentalRepository;
    private readonly IUnitOfWork<CatalogDbContext> _catalogUnitOfWork;
    private readonly IUnitOfWork<RentalDbContext> _rentalUnitOfWork;

    public RentalService(
        IMovieRepository movieRepository,
        IRentalRepository rentalRepository,
        IUnitOfWork<CatalogDbContext> catalogUnitOfWork,
        IUnitOfWork<RentalDbContext> rentalUnitOfWork)
    {
        _movieRepository = movieRepository;
        _rentalRepository = rentalRepository;
        _catalogUnitOfWork = catalogUnitOfWork;
        _rentalUnitOfWork = rentalUnitOfWork;
    }

    public async Task<Rental> RentMovieAsync(
        int movieId,
        int customerId,
        CancellationToken cancellationToken = default)
    {
        var customer = await _rentalRepository.GetCustomerByIdAsync(customerId, cancellationToken);
        if (customer == null)
        {
            throw new InvalidOperationException("Le profil client associé à ce compte est introuvable.");
        }

        var movie = await _movieRepository.GetTrackedByIdAsync(movieId, cancellationToken);
        if (movie == null || !movie.IsAvailable)
        {
            throw new InvalidOperationException("Ce film n'existe pas ou n'est plus disponible.");
        }

        movie.IsAvailable = false;
        try
        {
            await _catalogUnitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new InvalidOperationException(
                "Un autre client vient de louer ce film. Actualisez le catalogue.",
                exception);
        }

        var rental = new Rental
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        };

        try
        {
            await _rentalRepository.AddRentalAsync(rental, cancellationToken);
            await _rentalUnitOfWork.SaveChangesAsync(cancellationToken);
            return rental;
        }
        catch (Exception rentalException)
        {
            _rentalRepository.RemoveRental(rental);
            try
            {
                movie.IsAvailable = true;
                await _catalogUnitOfWork.SaveChangesAsync(CancellationToken.None);
            }
            catch (Exception compensationException)
            {
                throw new AggregateException(
                    "La location a échoué et la disponibilité du film n'a pas pu être rétablie.",
                    rentalException,
                    compensationException);
            }

            throw;
        }
    }

    public async Task<IReadOnlyList<Customer>> GetCustomersAsync(CancellationToken cancellationToken = default) =>
        await _rentalRepository.QueryCustomers()
            .OrderBy(customer => customer.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryAsync(
        int customerId,
        CancellationToken cancellationToken = default)
    {
        var rentals = await _rentalRepository.QueryRentals()
            .Where(rental => rental.CustomerId == customerId)
            .OrderByDescending(rental => rental.RentedAt)
            .ToListAsync(cancellationToken);
        var movies = await _movieRepository.GetByIdsAsync(
            rentals.Select(rental => rental.MovieId).Distinct().ToArray(),
            cancellationToken);
        var movieNames = movies.ToDictionary(movie => movie.Id, movie => movie.Name);

        return rentals.Select(rental => new RentalHistoryItemVm
        {
            Id = rental.Id,
            MovieId = rental.MovieId,
            MovieName = movieNames.GetValueOrDefault(rental.MovieId, "Film supprimé"),
            RentedAt = rental.RentedAt,
            ReturnedAt = rental.ReturnedAt
        }).ToList();
    }

    public async Task<IReadOnlyList<Rental>> GetLastRentalsAsync(
        int customerId,
        int count,
        CancellationToken cancellationToken = default) =>
        await _rentalRepository.QueryRentals()
            .Where(rental => rental.CustomerId == customerId)
            .OrderByDescending(rental => rental.RentedAt)
            .Take(Math.Clamp(count, 1, 100))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RentedMovieCountVm>> GetMostRentedMoviesAsync(
        int top,
        CancellationToken cancellationToken = default)
    {
        var counts = await _rentalRepository.QueryRentals()
            .GroupBy(rental => rental.MovieId)
            .Select(group => new { MovieId = group.Key, Count = group.Count() })
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.MovieId)
            .Take(Math.Clamp(top, 1, 100))
            .ToListAsync(cancellationToken);
        var movies = await _movieRepository.GetByIdsAsync(
            counts.Select(item => item.MovieId).ToArray(),
            cancellationToken);
        var movieNames = movies.ToDictionary(movie => movie.Id, movie => movie.Name);

        return counts.Select(item => new RentedMovieCountVm
        {
            MovieId = item.MovieId,
            MovieName = movieNames.GetValueOrDefault(item.MovieId, "Film supprimé"),
            RentalCount = item.Count
        }).ToList();
    }

    public async Task<IReadOnlyList<MovieListItemVm>> GetNeverRentedMoviesAsync(
        CancellationToken cancellationToken = default)
    {
        var movies = await _movieRepository.Query()
            .Select(movie => new MovieListItemVm
            {
                Id = movie.Id,
                GenreId = movie.GenreId,
                Name = movie.Name,
                GenreName = movie.Genre!.Name,
                IsAvailable = movie.IsAvailable
            })
            .ToListAsync(cancellationToken);
        var rentedMovieIds = await _rentalRepository.QueryRentals()
            .Select(rental => rental.MovieId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return movies.ExceptBy(rentedMovieIds, movie => movie.Id).ToList();
    }

    public async Task<double> GetAverageRentalsPerCustomerAsync(CancellationToken cancellationToken = default)
    {
        var countsByCustomer = await _rentalRepository.QueryCustomers()
            .GroupJoin(
                _rentalRepository.QueryRentals(),
                customer => customer.Id,
                rental => rental.CustomerId,
                (_, rentals) => rentals.Count())
            .ToListAsync(cancellationToken);
        if (countsByCustomer.Count == 0)
        {
            return 0;
        }

        return countsByCustomer.Average();
    }

    public async Task<RentalDetailsVm?> GetRentalDetailsForCustomerAsync(
        int rentalId,
        int customerId,
        CancellationToken cancellationToken = default)
    {
        var rental = await _rentalRepository.QueryRentals()
            .Where(item => item.Id == rentalId && item.CustomerId == customerId)
            .Select(item => new
            {
                item.Id,
                item.MovieId,
                item.RentedAt,
                item.ReturnedAt
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (rental == null)
        {
            return null;
        }

        var movie = await _movieRepository.GetByIdsAsync(new[] { rental.MovieId }, cancellationToken);
        return new RentalDetailsVm
        {
            Id = rental.Id,
            MovieId = rental.MovieId,
            MovieName = movie.FirstOrDefault()?.Name ?? "Film supprimé",
            RentedAt = rental.RentedAt,
            ReturnedAt = rental.ReturnedAt
        };
    }
}
