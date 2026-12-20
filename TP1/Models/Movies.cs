using System.ComponentModel.DataAnnotations;

namespace TP1.Models;

public class Movie
{
    public int Id { get; set; }

    [Display(Name = "Titre")]
    public string Name { get; set; } = "";

    [Display(Name = "Description")]
    public string Description { get; set; } = "";

    [Display(Name = "Réalisateur")]
    public string Director { get; set; } = "";

    [Display(Name = "Année")]
    public int ReleaseYear { get; set; }

    [Display(Name = "Durée (min)")]
    public int DurationMinutes { get; set; }

    [Display(Name = "Note")]
    public double Rating { get; set; }          // 0 to 10

    [Display(Name = "Genre")]
    public string GenreName { get; set; } = "";

    [Display(Name = "Disponible")]
    public bool IsAvailable { get; set; } = true;
}