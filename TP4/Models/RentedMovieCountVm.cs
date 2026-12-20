namespace TP4.Models;

public class RentedMovieCountVm
{
    public int MovieId { get; set; }
    public string MovieName { get; set; } = string.Empty;
    public int RentalCount { get; set; }
}
