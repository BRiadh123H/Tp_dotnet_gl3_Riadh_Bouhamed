using System.ComponentModel.DataAnnotations;

namespace TP3.Models;

public class Rental
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int MovieId { get; set; }

    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public DateTime RentedAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
}
