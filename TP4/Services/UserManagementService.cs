using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TP4.Models;

namespace TP4.Services;

public class UserManagementService : IUserManagementService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserManagementService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IReadOnlyList<UserListItemVm>> GetUsersAsync(
        CancellationToken cancellationToken = default) =>
        await _userManager.Users
            .OrderBy(user => user.Email)
            .Select(user => new UserListItemVm
            {
                Email = user.Email ?? string.Empty,
                City = user.City
            })
            .ToListAsync(cancellationToken);
}
