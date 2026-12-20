using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TP3.Data;
using TP3.Models;
using TP3.Services;

namespace TP3.Controllers;

public class RentalController : Controller
{
    private readonly ApplicationDbContext _catalogDb;
    private readonly RentalDbContext _rentalDb;
    private readonly RentalService _rentalService;

    public RentalController(
        ApplicationDbContext catalogDb,
        RentalDbContext rentalDb,
        RentalService rentalService)
    {
        _catalogDb = catalogDb;
        _rentalDb = rentalDb;
        _rentalService = rentalService;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int movieId)
    {
        var movie = await _catalogDb.Movies
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == movieId && item.IsAvailable);
        if (movie == null) return NotFound();

        var model = new RentalCreateViewModel
        {
            MovieId = movie.Id,
            MovieName = movie.Name
        };
        await LoadCustomers();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RentalCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await ReloadMovieAndCustomers(model);
            return View(model);
        }

        try
        {
            await _rentalService.RentMovieAsync(model.MovieId, model.CustomerId);
            return RedirectToAction("Details", "Movie", new { id = model.MovieId });
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await ReloadMovieAndCustomers(model);
            return View(model);
        }
    }

    private async Task ReloadMovieAndCustomers(RentalCreateViewModel model)
    {
        model.MovieName = await _catalogDb.Movies
            .Where(movie => movie.Id == model.MovieId)
            .Select(movie => movie.Name)
            .FirstOrDefaultAsync() ?? string.Empty;
        await LoadCustomers(model.CustomerId);
    }

    private async Task LoadCustomers(int? selectedCustomerId = null)
    {
        var customers = await _rentalDb.Customers
            .AsNoTracking()
            .OrderBy(customer => customer.Name)
            .ToListAsync();
        ViewBag.Customers = new SelectList(customers, "Id", "Name", selectedCustomerId);
    }
}
