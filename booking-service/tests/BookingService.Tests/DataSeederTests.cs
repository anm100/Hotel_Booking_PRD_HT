using BookingService.Domain.Entities;
using BookingService.Domain.Enums;
using BookingService.Infrastructure.Persistence;
using BookingService.Infrastructure.Seed;
using Microsoft.EntityFrameworkCore;

namespace BookingService.Tests;

public class DataSeederTests
{
    [Fact]
    public async Task SeedAsync_Should_Add_Rooms_When_Database_Is_Empty()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_SeedRooms")
            .Options;

        using var context = new BookingDbContext(options);
        
        // Ensure database is empty
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        // Act
        await DataSeeder.SeedAsync(context);

        // Assert
        var rooms = await context.Rooms.ToListAsync();
        Assert.Equal(4, rooms.Count);
        Assert.Contains(rooms, r => r.RoomNumber == "101" && r.RoomType == RoomType.Standard);
        Assert.Contains(rooms, r => r.RoomNumber == "102" && r.RoomType == RoomType.Standard);
        Assert.Contains(rooms, r => r.RoomNumber == "201" && r.RoomType == RoomType.Deluxe);
        Assert.Contains(rooms, r => r.RoomNumber == "301" && r.RoomType == RoomType.Suite);
        Assert.All(rooms, r => Assert.Equal(RoomStatus.Active, r.Status));
    }

    [Fact]
    public async Task SeedAsync_Should_Add_Guests_When_Database_Is_Empty()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_SeedGuests")
            .Options;

        using var context = new BookingDbContext(options);
        
        // Ensure database is empty
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        // Act
        await DataSeeder.SeedAsync(context);

        // Assert
        var guests = await context.Guests.ToListAsync();
        Assert.Equal(2, guests.Count);
        Assert.Contains(guests, g => g.FirstName == "John" && g.LastName == "Doe" && g.Email == "john@example.com");
        Assert.Contains(guests, g => g.FirstName == "Sarah" && g.LastName == "Smith" && g.Email == "sarah@example.com");
    }

    [Fact]
    public async Task SeedAsync_Should_Not_Duplicate_Rooms_When_Already_Exist()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_NoDuplicateRooms")
            .Options;

        using var context = new BookingDbContext(options);
        
        // Ensure database is empty
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        // Add a room first
        context.Rooms.Add(new Room 
        { 
            RoomNumber = "999", 
            RoomType = RoomType.Standard, 
            Status = RoomStatus.Active 
        });
        await context.SaveChangesAsync();

        // Act - seed should not add more rooms
        await DataSeeder.SeedAsync(context);

        // Assert - should still have only 1 room
        var rooms = await context.Rooms.ToListAsync();
        Assert.Single(rooms);
        Assert.Equal("999", rooms[0].RoomNumber);
    }

    [Fact]
    public async Task SeedAsync_Should_Not_Duplicate_Guests_When_Already_Exist()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_NoDuplicateGuests")
            .Options;

        using var context = new BookingDbContext(options);
        
        // Ensure database is empty
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        // Add a guest first
        context.Guests.Add(new Guest 
        { 
            FirstName = "Test", 
            LastName = "User", 
            Email = "test@test.com", 
            Phone = "+1234567890" 
        });
        await context.SaveChangesAsync();

        // Act - seed should not add more guests
        await DataSeeder.SeedAsync(context);

        // Assert - should still have only 1 guest
        var guests = await context.Guests.ToListAsync();
        Assert.Single(guests);
        Assert.Equal("Test", guests[0].FirstName);
    }

    [Fact]
    public async Task SeedAsync_Should_Handle_Multiple_Calls_Safely()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_MultipleCalls")
            .Options;

        using var context = new BookingDbContext(options);
        
        // Ensure database is empty
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        // Act - call seed multiple times
        await DataSeeder.SeedAsync(context);
        await DataSeeder.SeedAsync(context);
        await DataSeeder.SeedAsync(context);

        // Assert - should still have correct counts
        var rooms = await context.Rooms.ToListAsync();
        var guests = await context.Guests.ToListAsync();
        
        Assert.Equal(4, rooms.Count);
        Assert.Equal(2, guests.Count);
    }

    [Fact]
    public async Task SeedAsync_Should_Seed_Both_Rooms_And_Guests_Together()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_BothEntities")
            .Options;

        using var context = new BookingDbContext(options);
        
        // Ensure database is empty
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        // Act
        await DataSeeder.SeedAsync(context);

        // Assert both entities were seeded
        var rooms = await context.Rooms.ToListAsync();
        var guests = await context.Guests.ToListAsync();
        
        Assert.Equal(4, rooms.Count);
        Assert.Equal(2, guests.Count);
    }

    [Fact]
    public async Task SeedAsync_Should_Only_Seed_Rooms_If_Guests_Already_Exist()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_OnlyRooms")
            .Options;

        using var context = new BookingDbContext(options);
        
        // Ensure database is empty
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        // Add a guest first
        context.Guests.Add(new Guest 
        { 
            FirstName = "Existing", 
            LastName = "Guest", 
            Email = "existing@test.com", 
            Phone = "+1111111111" 
        });
        await context.SaveChangesAsync();

        // Act
        await DataSeeder.SeedAsync(context);

        // Assert - rooms should be seeded, but guests should not be duplicated
        var rooms = await context.Rooms.ToListAsync();
        var guests = await context.Guests.ToListAsync();
        
        Assert.Equal(4, rooms.Count);
        Assert.Single(guests); // Only the existing guest
        Assert.Equal("Existing", guests[0].FirstName);
    }

    [Fact]
    public async Task SeedAsync_Should_Only_Seed_Guests_If_Rooms_Already_Exist()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_OnlyGuests")
            .Options;

        using var context = new BookingDbContext(options);
        
        // Ensure database is empty
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        // Add a room first
        context.Rooms.Add(new Room 
        { 
            RoomNumber = "888", 
            RoomType = RoomType.Suite, 
            Status = RoomStatus.Active 
        });
        await context.SaveChangesAsync();

        // Act
        await DataSeeder.SeedAsync(context);

        // Assert - guests should be seeded, but rooms should not be duplicated
        var rooms = await context.Rooms.ToListAsync();
        var guests = await context.Guests.ToListAsync();
        
        Assert.Single(rooms); // Only the existing room
        Assert.Equal(2, guests.Count);
        Assert.Equal("888", rooms[0].RoomNumber);
    }

    [Fact]
    public async Task All_Seeded_Rooms_Should_Have_Unique_Room_Numbers()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_UniqueRoomNumbers")
            .Options;

        using var context = new BookingDbContext(options);
        
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        // Act
        await DataSeeder.SeedAsync(context);

        // Assert
        var rooms = await context.Rooms.ToListAsync();
        var roomNumbers = rooms.Select(r => r.RoomNumber).ToList();
        
        Assert.Equal(roomNumbers.Count, roomNumbers.Distinct().Count());
    }

    [Fact]
    public async Task All_Seeded_Guests_Should_Have_Valid_Contact_Information()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ValidGuestInfo")
            .Options;

        using var context = new BookingDbContext(options);
        
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        // Act
        await DataSeeder.SeedAsync(context);

        // Assert
        var guests = await context.Guests.ToListAsync();
        
        Assert.All(guests, g =>
        {
            Assert.False(string.IsNullOrWhiteSpace(g.FirstName));
            Assert.False(string.IsNullOrWhiteSpace(g.LastName));
            Assert.False(string.IsNullOrWhiteSpace(g.Email));
            Assert.Contains("@", g.Email);
            Assert.False(string.IsNullOrWhiteSpace(g.Phone));
        });
    }
}
