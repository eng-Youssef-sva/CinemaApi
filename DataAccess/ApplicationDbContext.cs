using CinemaApi.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaApi.DataAccess
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Movie> Movies => Set<Movie>();
        public DbSet<Actor> Actors => Set<Actor>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Cinema> Cinemas => Set<Cinema>();
        public DbSet<ActorMovie> ActorMovies => Set<ActorMovie>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Movie>().Property(movie => movie.Price).HasPrecision(18, 2);
            modelBuilder.Entity<ActorMovie>().HasKey(link => new { link.ActorId, link.MovieId });
            modelBuilder.Entity<ActorMovie>()
                .HasOne(link => link.Actor).WithMany(actor => actor.ActorMovies).HasForeignKey(link => link.ActorId);
            modelBuilder.Entity<ActorMovie>()
                .HasOne(link => link.Movie).WithMany(movie => movie.ActorMovies).HasForeignKey(link => link.MovieId);
        }
    }
}

