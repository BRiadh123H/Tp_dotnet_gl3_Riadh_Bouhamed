using TP4.Models;

namespace TP4.Services;

public interface IUserManagementService
{
    Task<IReadOnlyList<UserListItemVm>> GetUsersAsync(CancellationToken cancellationToken = default);
}
