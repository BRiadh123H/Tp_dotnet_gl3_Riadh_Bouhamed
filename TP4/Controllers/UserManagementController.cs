using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TP4.Services;

namespace TP4.Controllers;

[Authorize(Roles = "Admin")]
public class UserManagementController : Controller
{
    private readonly IUserManagementService _userManagementService;

    public UserManagementController(IUserManagementService userManagementService)
    {
        _userManagementService = userManagementService;
    }

    public async Task<IActionResult> Index() =>
        View(await _userManagementService.GetUsersAsync());
}
