using BookingService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookingService.Infrastructure.Persistence;

public class BookingDbContext : DbContext
{
    public BookingDbContext(DbContextOptions<BookingDbContext> options) : base(options)
    {
    }

    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Guest> Guests => Set<Guest>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Room>(entity =>
        {
            entity.Property(x => x.RoomNumber).HasMaxLength(20).IsRequired();
            entity.HasIndex(x => x.RoomNumber).IsUnique();
        });

        modelBuilder.Entity<Guest>(entity =>
        {
            entity.Property(x => x.FirstName).HasMaxLength(80).IsRequired();
            entity.Property(x => x.LastName).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(30).IsRequired();
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.Property(x => x.TotalAmount).HasColumnType("numeric(10,2)");
            entity.HasIndex(x => new { x.RoomId, x.CheckIn, x.CheckOut });
            entity.HasIndex(x => x.GuestId);

            entity.HasOne(x => x.Room)
                .WithMany(r => r.Bookings)
                .HasForeignKey(x => x.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Guest)
                .WithMany(g => g.Bookings)
                .HasForeignKey(x => x.GuestId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.Property(x => x.Action).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EntityType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EntityId).HasMaxLength(80).IsRequired();
            entity.Property(x => x.UserId).HasMaxLength(80).IsRequired();
        });
    }
}
