using Microsoft.EntityFrameworkCore;
using TP4.Data;
using TP4.Models;

namespace TP4.Repositories;

public class RentalRepository : IRentalRepository
{
    private readonly RentalDbContext _context;

    public RentalRepository(RentalDbContext context)
    {
        _context = context;
    }

    public IQueryable<Rental> QueryRentals() => _context.Rentals.AsNoTracking();

    public IQueryable<Customer> QueryCustomers() => _context.Customers.AsNoTracking();

    public Task<Customer?> GetCustomerByIdAsync(int customerId, CancellationToken cancellationToken = default) =>
        _context.Customers.FindAsync(new object[] { customerId }, cancellationToken).AsTask();

    public async Task AddCustomerAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        await _context.Customers.AddAsync(customer, cancellationToken);
    }

    public void RemoveCustomer(Customer customer) => _context.Customers.Remove(customer);

    public async Task AddRentalAsync(Rental rental, CancellationToken cancellationToken = default)
    {
        await _context.Rentals.AddAsync(rental, cancellationToken);
    }

    public void RemoveRental(Rental rental) => _context.Rentals.Remove(rental);

    public Task<Rental?> GetRentalByIdAsync(int rentalId, CancellationToken cancellationToken = default) =>
        _context.Rentals.FindAsync(new object[] { rentalId }, cancellationToken).AsTask();
}
