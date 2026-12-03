using EventManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.FullName).HasMaxLength(150);
            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<Event>(e =>
        {
            e.Property(x => x.Price).HasColumnType("decimal(18,2)");
            e.Property(x => x.Category).HasMaxLength(100);
            e.Property(x => x.Status).HasMaxLength(20);
            e.HasOne(x => x.Organiser).WithMany(u => u.OrganisedEvents)
                .HasForeignKey(x => x.OrganiserId);
        });

        b.Entity<Booking>(e =>
        {
            e.Property(x => x.Status).HasMaxLength(20);
            e.HasOne(x => x.Event).WithMany(ev => ev.Bookings)
                .HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.User).WithMany(u => u.Bookings)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

            // A user can hold only ONE active (non-cancelled) registration per event => no duplicates
            e.HasIndex(x => new { x.EventId, x.UserId })
                .IsUnique()
                .HasFilter("[Status] <> 'Cancelled'");
        });

        b.Entity<Notification>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Type).HasMaxLength(30);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.UserId, x.IsRead });
        });
    }
}
