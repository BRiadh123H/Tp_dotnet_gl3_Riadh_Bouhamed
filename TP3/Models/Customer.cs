using System.ComponentModel.DataAnnotations;

namespace TP3.Models;

public class Customer
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du client est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le nom du client ne peut pas dépasser 100 caractères.")]
    public string Name { get; set; } = string.Empty;
    public int MembershipTypeId { get; set; }
    public MembershipType? MembershipType { get; set; }
    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
}