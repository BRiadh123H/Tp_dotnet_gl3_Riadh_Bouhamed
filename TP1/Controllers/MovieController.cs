using Microsoft.AspNetCore.Mvc;
using TP1.Models;

namespace TP1.Controllers;

public class MovieController : Controller
{
    private static readonly List<Movie> _movies = new()
    {
        new() { Id = 1, Name = "Inception", Director = "Christopher Nolan", ReleaseYear = 2010,
                DurationMinutes = 148, Rating = 8.8, GenreName = "Science-fiction",
                Description = "Un voleur qui s'infiltre dans les rêves doit implanter une idée dans l'esprit d'un dirigeant." },
        new() { Id = 2, Name = "Gladiator", Director = "Ridley Scott", ReleaseYear = 2000,
                DurationMinutes = 155, Rating = 8.5, GenreName = "Action",
                Description = "Un général romain trahi devient gladiateur et cherche à venger sa famille." },
        new() { Id = 3, Name = "Interstellar", Director = "Christopher Nolan", ReleaseYear = 2014,
                DurationMinutes = 169, Rating = 8.7, GenreName = "Science-fiction", IsAvailable = false,
                Description = "Des explorateurs traversent un trou de ver pour sauver l'humanité." },
    };

    public IActionResult Index() => View(_movies);

    public IActionResult Details(int id)
    {
        var movie = _movies.FirstOrDefault(m => m.Id == id);
        if (movie is null) return NotFound();
        return View(movie);
    }
}