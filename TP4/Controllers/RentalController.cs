using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TP4.Models;
using TP4.Services;

namespace TP4.Controllers;

[Authorize(Roles = "Customer")]
public class RentalController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRentalService _rentalService;

    public RentalController(
        UserManager<ApplicationUser> userManager,
        IRentalService rentalService)
    {
        _userManager = userManager;
        _rentalService = rentalService;
    }

    [HttpPost("/Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        var user = await _userManager.FindByIdAsync(userId);
        if (user?.CustomerId == null) return Forbid();

        try
        {
            await _rentalService.RentMovieAsync(movieId, user.CustomerId.Value);
        }
        catch (InvalidOperationException exception)
        {
            TempData["RentalError"] = exception.Message;
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        return RedirectToAction(nameof(MesLocations));
    }

    [HttpGet("/Rental/MesLocations")]
    public async Task<IActionResult> MesLocations()
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        var user = await _userManager.FindByIdAsync(userId);
        if (user?.CustomerId == null) return Forbid();

        return View(await _rentalService.GetRentalHistoryAsync(user.CustomerId.Value));
    }

    [HttpGet("/Rental/Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        var user = await _userManager.FindByIdAsync(userId);
        if (user?.CustomerId == null) return Forbid();

        var rental = await _rentalService.GetRentalDetailsForCustomerAsync(id, user.CustomerId.Value);
        return rental == null ? NotFound() : View(rental);
    }
}
