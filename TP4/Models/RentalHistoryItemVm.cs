namespace TP4.Models;

public class RentalHistoryItemVm
{
    public int Id { get; set; }
    public int MovieId { get; set; }
    public string MovieName { get; set; } = string.Empty;
    public DateTime RentedAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
}
