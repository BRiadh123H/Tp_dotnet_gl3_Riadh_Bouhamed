using System.ComponentModel.DataAnnotations;

namespace TP3.Models;

public class MembershipType
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 100000)]
    public decimal SignUpFee { get; set; }

    [Range(0, 100)]
    public byte DiscountRate { get; set; }

    public ICollection<Customer> Customers { get; set; } = new List<Customer>();
}
