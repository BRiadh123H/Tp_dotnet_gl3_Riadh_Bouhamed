using Microsoft.AspNetCore.Identity;
using TP4.Models;

namespace TP4.Services;

public interface IAccountRegistrationService
{
    Task<IdentityResult> RegisterCustomerAsync(
        string email,
        string password,
        string? city,
        CancellationToken cancellationToken = default);
}
