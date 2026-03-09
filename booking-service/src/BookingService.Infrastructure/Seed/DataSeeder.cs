using BookingService.Domain.Entities;
using BookingService.Domain.Enums;
using BookingService.Infrastructure.Persistence;

namespace BookingService.Infrastructure.Seed;

public static class DataSeeder
{
    public static async Task SeedAsync(BookingDbContext dbContext)
    {
        if (!dbContext.Rooms.Any())
        {
            var rooms = new List<Room>
            {
                new() { RoomNumber = "101", RoomType = RoomType.Standard, Status = RoomStatus.Active },
                new() { RoomNumber = "102", RoomType = RoomType.Standard, Status = RoomStatus.Active },
                new() { RoomNumber = "201", RoomType = RoomType.Deluxe, Status = RoomStatus.Active },
                new() { RoomNumber = "301", RoomType = RoomType.Suite, Status = RoomStatus.Active }
            };

            dbContext.Rooms.AddRange(rooms);
        }

        if (!dbContext.Guests.Any())
        {
            dbContext.Guests.AddRange(
                new Guest { FirstName = "John", LastName = "Doe", Email = "john@example.com", Phone = "+1-202-555-0101" },
                new Guest { FirstName = "Sarah", LastName = "Smith", Email = "sarah@example.com", Phone = "+1-202-555-0102" });
        }

        await dbContext.SaveChangesAsync();
    }
}
