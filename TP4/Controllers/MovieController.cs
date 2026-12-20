using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using TP4.Models;
using TP4.Services;

namespace TP4.Controllers;

public class MovieController : Controller
{
    private readonly IMovieService _movieService;
    private readonly IGenreService _genreService;
    private readonly IReviewService _reviewService;
    private readonly ILogger<MovieController> _logger;

    public MovieController(
        IMovieService movieService,
        IGenreService genreService,
        IReviewService reviewService,
        ILogger<MovieController> logger)
    {
        _movieService = movieService;
        _genreService = genreService;
        _reviewService = reviewService;
        _logger = logger;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(string? keyword, int? genreId, bool onlyAvailable = false, int page = 1)
    {
        var result = await _movieService.SearchAsync(keyword, genreId, onlyAvailable, page);
        result.Keyword = keyword;
        result.GenreId = genreId;
        result.OnlyAvailable = onlyAvailable;
        return View(result);
    }

    [AllowAnonymous]
    public async Task<IActionResult> AvailableByGenre(int genreId, int page = 1)
    {
        var result = await _movieService.GetAvailableByGenrePageAsync(genreId, page);
        result.GenreId = genreId;
        result.OnlyAvailable = true;
        return View("Index", result);
    }

    [AllowAnonymous]
    public async Task<IActionResult> GenreCounts() =>
        View(await _movieService.GetMovieCountByGenreAsync());

    [AllowAnonymous]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var movie = await _movieService.GetByIdAsync(id.Value);
        if (movie == null) return NotFound();
        return View(await BuildDetailsViewModel(movie));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [AllowAnonymous]
    public async Task<IActionResult> AddReview([Bind(Prefix = "NewReview")] ReviewInputModel newReview)
    {
        var movie = await _movieService.GetByIdAsync(newReview.MovieId);
        if (movie == null) return NotFound();

        if (!ModelState.IsValid)
        {
            return View("Details", await BuildDetailsViewModel(movie, newReview));
        }

        var review = new Review
        {
            MovieId = newReview.MovieId,
            Rating = newReview.Rating,
            Comment = newReview.Comment,
            Tags = (newReview.Tags ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            Spoiler = newReview.Spoiler,
            Language = newReview.Language
        };

        try
        {
            await _reviewService.AddAsync(review);
        }
        catch (MongoException exception)
        {
            _logger.LogWarning(exception, "Unable to save a review for movie {MovieId}.", newReview.MovieId);
            ModelState.AddModelError(string.Empty, "Le service d'avis est indisponible. L'avis n'a pas été enregistré.");
            return View("Details", await BuildDetailsViewModel(movie, newReview));
        }

        return RedirectToAction(nameof(Details), new { id = newReview.MovieId });
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        await LoadGenres();
        return View(new Movie { IsAvailable = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (!ModelState.IsValid)
        {
            await LoadGenres(movie.GenreId);
            return View(movie);
        }

        await _movieService.CreateAsync(movie);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var movie = await _movieService.GetByIdAsync(id.Value);
        if (movie == null) return NotFound();
        await LoadGenres(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId,RowVersion")] Movie movie)
    {
        if (id != movie.Id) return NotFound();
        if (!ModelState.IsValid)
        {
            await LoadGenres(movie.GenreId);
            return View(movie);
        }

        try
        {
            var updated = await _movieService.UpdateAsync(movie);
            if (!updated)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["CatalogMessage"] = "Le film a été modifié par un autre utilisateur. Vérifiez les données et réessayez.";
            return RedirectToAction(nameof(Edit), new { id });
        }
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var movie = await _movieService.GetByIdAsync(id.Value);
        return movie == null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _movieService.GetTrackedByIdAsync(id);
        if (movie != null)
        {
            await _movieService.DeleteAsync(movie);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadGenres(int? selectedGenreId = null)
    {
        var genres = await _genreService.GetAllAsync();
        ViewBag.Genres = new SelectList(genres, "Id", "Name", selectedGenreId);
    }

    private async Task<MovieDetailsViewModel> BuildDetailsViewModel(
        Movie movie,
        ReviewInputModel? newReview = null)
    {
        List<Review> reviews;
        var reviewStoreAvailable = true;
        try
        {
            reviews = await _reviewService.GetForMovieAsync(movie.Id);
        }
        catch (MongoException exception)
        {
            _logger.LogWarning(exception, "Unable to load reviews for movie {MovieId}.", movie.Id);
            reviews = new List<Review>();
            reviewStoreAvailable = false;
        }

        return new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = reviews,
            AverageRating = reviews.Count == 0 ? null : reviews.Average(review => review.Rating),
            IsReviewStoreAvailable = reviewStoreAvailable,
            NewReview = newReview ?? new ReviewInputModel { MovieId = movie.Id }
        };
    }
}
