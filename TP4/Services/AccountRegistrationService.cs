using Microsoft.AspNetCore.Identity;
using TP4.Data;
using TP4.Models;
using TP4.Repositories;

namespace TP4.Services;

public class AccountRegistrationService : IAccountRegistrationService
{
    private readonly IRentalRepository _rentalRepository;
    private readonly IUnitOfWork<RentalDbContext> _rentalUnitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;

    public AccountRegistrationService(
        IRentalRepository rentalRepository,
        IUnitOfWork<RentalDbContext> rentalUnitOfWork,
        UserManager<ApplicationUser> userManager)
    {
        _rentalRepository = rentalRepository;
        _rentalUnitOfWork = rentalUnitOfWork;
        _userManager = userManager;
    }

    public async Task<IdentityResult> RegisterCustomerAsync(
        string email,
        string password,
        string? city,
        CancellationToken cancellationToken = default)
    {
        var customer = new Customer
        {
            Name = email,
            MembershipTypeId = 1
        };
        await _rentalRepository.AddCustomerAsync(customer, cancellationToken);
        await _rentalUnitOfWork.SaveChangesAsync(cancellationToken);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            City = city,
            CustomerId = customer.Id
        };

        var userCreated = false;
        var customerCompensated = false;
        try
        {
            var createResult = await _userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                await CompensateCustomerAsync(customer);
                customerCompensated = true;
                return createResult;
            }
            userCreated = true;

            var roleResult = await _userManager.AddToRoleAsync(user, "Customer");
            if (roleResult.Succeeded)
            {
                return IdentityResult.Success;
            }

            var deleteUserResult = await _userManager.DeleteAsync(user);
            if (!deleteUserResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Impossible de supprimer l'utilisateur après l'échec de son attribution au rôle: {Describe(deleteUserResult)}");
            }
            userCreated = false;

            await CompensateCustomerAsync(customer);
            customerCompensated = true;
            return roleResult;
        }
        catch (Exception registrationException)
        {
            if (customerCompensated)
            {
                throw;
            }

            try
            {
                if (userCreated)
                {
                    var deleteUserResult = await _userManager.DeleteAsync(user);
                    if (!deleteUserResult.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Impossible de supprimer le compte Identity pendant la compensation: {Describe(deleteUserResult)}");
                    }
                }

                await CompensateCustomerAsync(customer);
            }
            catch (Exception compensationException)
            {
                throw new AggregateException(
                    "L'inscription a échoué et le profil client n'a pas pu être supprimé.",
                    registrationException,
                    compensationException);
            }

            throw;
        }
    }

    private async Task CompensateCustomerAsync(Customer customer)
    {
        _rentalRepository.RemoveCustomer(customer);
        await _rentalUnitOfWork.SaveChangesAsync(CancellationToken.None);
    }

    private static string Describe(IdentityResult result) =>
        string.Join("; ", result.Errors.Select(error => error.Description));
}
