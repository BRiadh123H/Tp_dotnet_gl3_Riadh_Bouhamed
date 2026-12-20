using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using TP3.Data;
using TP3.Models;
using TP3.Services;

namespace TP3.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ReviewService _reviewService;
    private readonly ILogger<MovieController> _logger;

    public MovieController(
        ApplicationDbContext db,
        ReviewService reviewService,
        ILogger<MovieController> logger)
    {
        _db = db;
        _reviewService = reviewService;
        _logger = logger;
    }

    public async Task<IActionResult> Index(string? sortOrder = null, int page = 1)
    {
        int pageSize = 5;

        var movies = _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .AsQueryable();

        // Sorting
        switch (sortOrder)
        {
            case "name_desc":
                movies = movies.OrderByDescending(m => m.Name);
                break;
            default:
                movies = movies.OrderBy(m => m.Name);
                break;
        }

        int totalMovies = await movies.CountAsync();

        var movieList = await movies
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling(totalMovies / (double)pageSize);
        ViewBag.SortOrder = sortOrder;
        ViewBag.NextSortOrder = sortOrder == "name_desc" ? "" : "name_desc";

        return View(movieList);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie == null) return NotFound();

        return View(await BuildDetailsViewModel(movie));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview([Bind(Prefix = "NewReview")] ReviewInputModel newReview)
    {
        var movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == newReview.MovieId);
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

    public async Task<IActionResult> Create()
    {
        await LoadGenres();
        return View(new Movie { IsAvailable = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (!ModelState.IsValid)
        {
            await LoadGenres(movie.GenreId);
            return View(movie);
        }
        movie.IsAvailable = true;
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var movie = await _db.Movies.FindAsync(id);
        if (movie == null) return NotFound();
        await LoadGenres(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie movie)
    {
        if (id != movie.Id) return NotFound();
        if (!ModelState.IsValid)
        {
            await LoadGenres(movie.GenreId);
            return View(movie);
        }

        var existingMovie = await _db.Movies.FindAsync(id);
        if (existingMovie == null) return NotFound();
        existingMovie.Name = movie.Name;
        existingMovie.GenreId = movie.GenreId;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie == null) return NotFound();
        return View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie != null)
        {
            _db.Movies.Remove(movie);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadGenres(int? selectedGenreId = null)
    {
        var genres = await _db.Genres
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .ToListAsync();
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
