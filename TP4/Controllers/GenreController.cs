using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TP4.Models;
using TP4.Services;

namespace TP4.Controllers;

public class GenreController : Controller
{
    private readonly IGenreService _genreService;

    public GenreController(IGenreService genreService)
    {
        _genreService = genreService;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index() => View(await _genreService.GetAllAsync());

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid)
        {
            return View(genre);
        }

        await _genreService.CreateAsync(genre);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var genre = await _genreService.GetByIdAsync(id.Value);
        return genre == null ? NotFound() : View(genre);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name")] Genre genre)
    {
        if (id != genre.Id) return NotFound();
        if (!ModelState.IsValid)
        {
            return View(genre);
        }

        return await _genreService.UpdateAsync(genre)
            ? RedirectToAction(nameof(Index))
            : NotFound();
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var genre = await _genreService.GetByIdAsync(id.Value);
        return genre == null ? NotFound() : View(genre);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var deleted = await _genreService.DeleteAsync(id);
        if (!deleted)
        {
            TempData["GenreError"] = "Un genre ne peut être supprimé que s'il ne contient aucun film.";
        }

        return RedirectToAction(nameof(Index));
    }
}
