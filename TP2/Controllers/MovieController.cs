using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TP2.Data;
using TP2.Models;

namespace TP2.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;

    public MovieController(ApplicationDbContext db)
    {
        _db = db;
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
        return View(movie);
    }

    public async Task<IActionResult> Create()
    {
        await LoadGenres();
        return View();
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

        _db.Update(movie);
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
}
