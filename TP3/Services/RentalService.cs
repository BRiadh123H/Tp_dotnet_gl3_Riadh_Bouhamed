using Microsoft.EntityFrameworkCore;
using TP3.Data;
using TP3.Models;

namespace TP3.Services;

public class RentalService
{
    private readonly ApplicationDbContext _catalogDb;
    private readonly RentalDbContext _rentalDb;

    public RentalService(ApplicationDbContext catalogDb, RentalDbContext rentalDb)
    {
        _catalogDb = catalogDb;
        _rentalDb = rentalDb;
    }

    public async Task<Rental> RentMovieAsync(int movieId, int customerId, CancellationToken cancellationToken = default)
    {
        var customerExists = await _rentalDb.Customers
            .AnyAsync(customer => customer.Id == customerId, cancellationToken);
        if (!customerExists)
        {
            throw new InvalidOperationException("Le client sélectionné n'existe pas.");
        }

        var reserved = await _catalogDb.Movies
            .Where(movie => movie.Id == movieId && movie.IsAvailable)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(movie => movie.IsAvailable, false),
                cancellationToken);

        if (reserved == 0)
        {
            throw new InvalidOperationException("Ce film n'existe pas ou n'est plus disponible.");
        }

        var rental = new Rental
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        };

        try
        {
            _rentalDb.Rentals.Add(rental);
            await _rentalDb.SaveChangesAsync(cancellationToken);
            return rental;
        }
        catch (Exception rentalException)
        {
            try
            {
                await _catalogDb.Movies
                    .Where(movie => movie.Id == movieId && !movie.IsAvailable)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(movie => movie.IsAvailable, true),
                        CancellationToken.None);
            }
            catch (Exception compensationException)
            {
                throw new AggregateException(
                    "La création de la location et la remise en disponibilité du film ont échoué.",
                    rentalException,
                    compensationException);
            }

            throw;
        }
    }
}
