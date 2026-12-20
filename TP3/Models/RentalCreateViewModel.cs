using System.ComponentModel.DataAnnotations;

namespace TP3.Models;

public class RentalCreateViewModel
{
    public int MovieId { get; set; }
    public string MovieName { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner un client.")]
    public int CustomerId { get; set; }
}
