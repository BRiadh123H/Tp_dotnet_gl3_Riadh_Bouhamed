using Microsoft.EntityFrameworkCore;
using TP4.Models;

namespace TP4.Data;

public class RentalDbContext : DbContext
{
    public RentalDbContext(DbContextOptions<RentalDbContext> options)
        : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();
    public DbSet<Rental> Rentals => Set<Rental>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<MembershipType>()
            .Property(membershipType => membershipType.SignUpFee)
            .HasPrecision(10, 2);

        modelBuilder.Entity<MembershipType>().HasData(
            new MembershipType { Id = 1, Name = "Standard", SignUpFee = 0, DiscountRate = 0 },
            new MembershipType { Id = 2, Name = "Premium", SignUpFee = 100, DiscountRate = 10 },
            new MembershipType { Id = 3, Name = "VIP", SignUpFee = 250, DiscountRate = 20 });

        modelBuilder.Entity<Customer>().HasData(
            new Customer { Id = 1, Name = "Alice Martin", MembershipTypeId = 1 },
            new Customer { Id = 2, Name = "Lucas Bernard", MembershipTypeId = 2 },
            new Customer { Id = 3, Name = "Emma Dubois", MembershipTypeId = 3 });

        modelBuilder.Entity<Rental>()
            .HasOne(rental => rental.Customer)
            .WithMany(customer => customer.Rentals)
            .HasForeignKey(rental => rental.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
