using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace TP4.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(100)]
    public string? City { get; set; }

    public int? CustomerId { get; set; }
}
