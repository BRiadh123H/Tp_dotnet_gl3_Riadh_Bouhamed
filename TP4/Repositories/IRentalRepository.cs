using TP4.Models;

namespace TP4.Repositories;

public interface IRentalRepository
{
    IQueryable<Rental> QueryRentals();
    IQueryable<Customer> QueryCustomers();
    Task<Customer?> GetCustomerByIdAsync(int customerId, CancellationToken cancellationToken = default);
    Task AddCustomerAsync(Customer customer, CancellationToken cancellationToken = default);
    void RemoveCustomer(Customer customer);
    Task AddRentalAsync(Rental rental, CancellationToken cancellationToken = default);
    void RemoveRental(Rental rental);
    Task<Rental?> GetRentalByIdAsync(int rentalId, CancellationToken cancellationToken = default);
}
