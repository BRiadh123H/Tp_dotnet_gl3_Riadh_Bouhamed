using Microsoft.EntityFrameworkCore;
using TP4.Models;

namespace TP4.Data
{
    public class CatalogDbContext : DbContext
    {
        public CatalogDbContext(
            DbContextOptions<CatalogDbContext> options)
            : base(options)
        {
        }

        public DbSet<Movie> Movies => Set<Movie>();
        public DbSet<Genre> Genres => Set<Genre>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Movie>()
                .Property(movie => movie.RowVersion)
                .IsRowVersion();

            modelBuilder.Entity<Genre>().HasData(
                new Genre { Id = 1, Name = "Action" },
                new Genre { Id = 2, Name = "Drame" },
                new Genre { Id = 3, Name = "Comédie" }
            );

            modelBuilder.Entity<Movie>().HasData(
                new Movie { Id = 1, Name = "Inception", GenreId = 1, IsAvailable = true },
                new Movie { Id = 2, Name = "Interstellar", GenreId = 2, IsAvailable = true },
                new Movie { Id = 3, Name = "Titanic", GenreId = 2, IsAvailable = true },
                new Movie { Id = 4, Name = "Avatar", GenreId = 1, IsAvailable = true },
                new Movie { Id = 5, Name = "Joker", GenreId = 2, IsAvailable = true },
                new Movie { Id = 6, Name = "Gladiator", GenreId = 1, IsAvailable = true },
                new Movie { Id = 7, Name = "The Matrix", GenreId = 1, IsAvailable = true },
                new Movie { Id = 8, Name = "Frozen", GenreId = 3, IsAvailable = true },
                new Movie { Id = 9, Name = "Coco", GenreId = 3, IsAvailable = true },
                new Movie { Id = 10, Name = "Iron Man", GenreId = 1, IsAvailable = true }
            );
        }
    }
}