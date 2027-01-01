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
        public DbSet<User> Users => Set<User>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<UserRole> UserRoles => Set<UserRole>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Movie>().Property(movie => movie.Price).HasPrecision(18, 2);
            modelBuilder.Entity<ActorMovie>().HasKey(link => new { link.ActorId, link.MovieId });
            modelBuilder.Entity<ActorMovie>()
                .HasOne(link => link.Actor).WithMany(actor => actor.ActorMovies).HasForeignKey(link => link.ActorId);
            modelBuilder.Entity<ActorMovie>()
                .HasOne(link => link.Movie).WithMany(movie => movie.ActorMovies).HasForeignKey(link => link.MovieId);

            // User-Role relationship
            modelBuilder.Entity<UserRole>().HasKey(ur => new { ur.UserId, ur.RoleId });
            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.User).WithMany(u => u.UserRoles).HasForeignKey(ur => ur.UserId);
            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.Role).WithMany(r => r.UserRoles).HasForeignKey(ur => ur.RoleId);

            // Seed default roles
            modelBuilder.Entity<Role>().HasData(
                new Role { Id = 1, Name = "Admin", Description = "Administrator role" },
                new Role { Id = 2, Name = "User", Description = "Regular user role" },
                new Role { Id = 3, Name = "Manager", Description = "Manager role" }
            );
        }
    }
}

