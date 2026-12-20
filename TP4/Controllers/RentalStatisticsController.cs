using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TP4.Models;
using TP4.Services;

namespace TP4.Controllers;

[Authorize(Roles = "Admin")]
public class RentalStatisticsController : Controller
{
    private readonly IRentalService _rentalService;

    public RentalStatisticsController(IRentalService rentalService)
    {
        _rentalService = rentalService;
    }

    public async Task<IActionResult> Index()
    {
        var model = new RentalStatisticsVm
        {
            MostRentedMovies = await _rentalService.GetMostRentedMoviesAsync(5),
            NeverRentedMovies = await _rentalService.GetNeverRentedMoviesAsync(),
            AverageRentalsPerCustomer = await _rentalService.GetAverageRentalsPerCustomerAsync()
        };
        return View(model);
    }
}
