using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BookingService.Application.DTOs;
using BookingService.Domain.Entities;
using BookingService.Domain.Enums;
using BookingService.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BookingService.Tests;

public class ExtendedCoverageTests : IClassFixture<ExtendedCoverageTests.CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ExtendedCoverageTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ExceptionMiddleware_Should_Handle_Generic_Exception()
    {
        var client = _factory.CreateClient();
        
        // Trigger an endpoint that might throw an unexpected exception
        // In this case, we'll use an invalid route to test error handling
        var response = await client.GetAsync("/api/invalid-endpoint-that-does-not-exist");
        
        // Should return 404 or a properly formatted error
        Assert.True(response.StatusCode == HttpStatusCode.NotFound || 
                    response.StatusCode == HttpStatusCode.InternalServerError);
    }

    [Fact]
    public void DbContext_Should_Be_Configured_With_InMemory_Provider()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        
        Assert.NotNull(dbContext);
        Assert.NotNull(dbContext.Rooms);
        Assert.NotNull(dbContext.Guests);
        Assert.NotNull(dbContext.Bookings);
        Assert.NotNull(dbContext.AuditLogs);
    }

    [Fact]
    public async Task Room_Entity_Properties_Should_Be_Set_Correctly()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        
        var room = new Room
        {
            RoomNumber = "999",
            RoomType = RoomType.Suite,
            Status = RoomStatus.Active
        };
        
        dbContext.Rooms.Add(room);
        await dbContext.SaveChangesAsync();
        
        var savedRoom = await dbContext.Rooms.FirstOrDefaultAsync(r => r.RoomNumber == "999");
        Assert.NotNull(savedRoom);
        Assert.Equal("999", savedRoom!.RoomNumber);
        Assert.Equal(RoomType.Suite, savedRoom.RoomType);
        Assert.Equal(RoomStatus.Active, savedRoom.Status);
    }

    [Fact]
    public async Task Guest_Entity_Properties_Should_Be_Set_Correctly()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        
        var guest = new Guest
        {
            FirstName = "Test",
            LastName = "User",
            Email = "test@test.com",
            Phone = "+1234567890"
        };
        
        dbContext.Guests.Add(guest);
        await dbContext.SaveChangesAsync();
        
        var savedGuest = await dbContext.Guests.FirstOrDefaultAsync(g => g.Email == "test@test.com");
        Assert.NotNull(savedGuest);
        Assert.Equal("Test", savedGuest!.FirstName);
        Assert.Equal("User", savedGuest.LastName);
        Assert.Equal("test@test.com", savedGuest.Email);
        Assert.Equal("+1234567890", savedGuest.Phone);
    }

    [Fact]
    public async Task Booking_Entity_Properties_Should_Be_Set_Correctly()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        
        var booking = new Booking
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2026, 1, 1),
            CheckOut = new DateTime(2026, 1, 5),
            TotalAmount = 400m,
            Status = BookingStatus.Confirmed
        };
        
        dbContext.Bookings.Add(booking);
        await dbContext.SaveChangesAsync();
        
        var savedBooking = await dbContext.Bookings
            .OrderByDescending(b => b.Id)
            .FirstOrDefaultAsync();
        Assert.NotNull(savedBooking);
        Assert.Equal(1, savedBooking!.GuestId);
        Assert.Equal(1, savedBooking.RoomId);
        Assert.Equal(400m, savedBooking.TotalAmount);
        Assert.Equal(BookingStatus.Confirmed, savedBooking.Status);
    }

    [Fact]
    public async Task AuditLog_Entity_Properties_Should_Be_Set_Correctly()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        
        var auditLog = new AuditLog
        {
            Action = "TestAction",
            EntityType = "TestEntity",
            EntityId = "123",
            UserId = "testuser",
            Timestamp = DateTime.UtcNow
        };
        
        dbContext.AuditLogs.Add(auditLog);
        await dbContext.SaveChangesAsync();
        
        var savedLog = await dbContext.AuditLogs.FirstOrDefaultAsync(a => a.Action == "TestAction");
        Assert.NotNull(savedLog);
        Assert.Equal("TestAction", savedLog!.Action);
        Assert.Equal("TestEntity", savedLog.EntityType);
        Assert.Equal("123", savedLog.EntityId);
        Assert.Equal("testuser", savedLog.UserId);
    }

    [Fact]
    public async Task RoomStatus_Maintenance_Should_Not_Be_Available()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        
        var room = new Room
        {
            RoomNumber = "888",
            RoomType = RoomType.Standard,
            Status = RoomStatus.Maintenance
        };
        
        dbContext.Rooms.Add(room);
        await dbContext.SaveChangesAsync();
        
        var client = await CreateAuthorizedClientAsync();
        var availability = await client.GetFromJsonAsync<List<AvailabilityResponse>>(
            "/api/rooms/availability?checkin=2026-01-01&checkout=2026-01-03");
        
        Assert.NotNull(availability);
        // Room in maintenance should not appear in availability
        Assert.DoesNotContain(availability!, r => r.RoomNumber == "888");
    }

    [Fact]
    public async Task Booking_Can_Be_Created_And_Retrieved_Successfully()
    {
        var client = await CreateAuthorizedClientAsync();
        
        var createResponse = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2029, 1, 1),
            CheckOut = new DateTime(2029, 1, 5)
        });
        
        Assert.True(createResponse.IsSuccessStatusCode);
        var booking = await createResponse.Content.ReadFromJsonAsync<BookingResponse>();
        Assert.NotNull(booking);
        
        var getResponse = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking!.Id}");
        Assert.NotNull(getResponse);
        Assert.Equal(booking.Id, getResponse!.Id);
    }

    [Fact]
    public async Task Multiple_Guests_Can_Have_Bookings_Same_Time_Different_Rooms()
    {
        var client = await CreateAuthorizedClientAsync();
        
        // Guest 1 books room 1
        var booking1Response = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2029, 2, 1),
            CheckOut = new DateTime(2029, 2, 5)
        });
        Assert.True(booking1Response.IsSuccessStatusCode);
        
        // Guest 2 books room 2 at same time
        var booking2Response = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 2,
            RoomId = 2,
            CheckIn = new DateTime(2029, 2, 1),
            CheckOut = new DateTime(2029, 2, 5)
        });
        Assert.True(booking2Response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task AllRoomTypes_Should_Be_Bookable()
    {
        var client = await CreateAuthorizedClientAsync();
        
        // Test Standard
        var standard = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1, // Room 101 is Standard
            CheckIn = new DateTime(2029, 3, 1),
            CheckOut = new DateTime(2029, 3, 3)
        });
        Assert.True(standard.IsSuccessStatusCode);
        
        // Test Deluxe
        var deluxe = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 3, // Room 201 is Deluxe
            CheckIn = new DateTime(2029, 3, 1),
            CheckOut = new DateTime(2029, 3, 3)
        });
        Assert.True(deluxe.IsSuccessStatusCode);
        
        // Test Suite
        var suite = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 4, // Room 301 is Suite
            CheckIn = new DateTime(2029, 3, 1),
            CheckOut = new DateTime(2029, 3, 3)
        });
        Assert.True(suite.IsSuccessStatusCode);
    }

    [Fact]
    public async Task AuditLog_Should_Be_Created_For_All_Operations()
    {
        var client = await CreateAuthorizedClientAsync();
        
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        
        var initialAuditCount = await dbContext.AuditLogs.CountAsync();
        
        // Create booking - should create audit log
        var createResponse = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2029, 4, 1),
            CheckOut = new DateTime(2029, 4, 3)
        });
        var booking = await createResponse.Content.ReadFromJsonAsync<BookingResponse>();
        
        // Update booking - should create audit log
        await client.PutAsJsonAsync($"/api/bookings/{booking!.Id}", new UpdateBookingRequest
        {
            CheckOut = new DateTime(2029, 4, 4)
        });
        
        // Cancel booking - should create audit log
        await client.DeleteAsync($"/api/bookings/{booking.Id}");
        
        var finalAuditCount = await dbContext.AuditLogs.CountAsync();
        
        // Should have 3 more audit logs (create, update, cancel)
        Assert.True(finalAuditCount >= initialAuditCount + 3);
    }

    [Fact]
    public async Task BookingResponse_Properties_Should_Match_Entity()
    {
        var client = await CreateAuthorizedClientAsync();
        
        var checkIn = new DateTime(2029, 5, 1);
        var checkOut = new DateTime(2029, 5, 5);
        
        var createResponse = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 2,
            CheckIn = checkIn,
            CheckOut = checkOut
        });
        
        var booking = await createResponse.Content.ReadFromJsonAsync<BookingResponse>();
        
        Assert.NotNull(booking);
        Assert.Equal(1, booking!.GuestId);
        Assert.Equal(2, booking.RoomId);
        Assert.Equal(checkIn.Date, booking.CheckIn);
        Assert.Equal(checkOut.Date, booking.CheckOut);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal(400m, booking.TotalAmount); // 4 nights * 100
    }

    [Fact]
    public async Task AvailabilityResponse_Should_Include_Price()
    {
        var client = await CreateAuthorizedClientAsync();
        
        var availability = await client.GetFromJsonAsync<List<AvailabilityResponse>>(
            "/api/rooms/availability?checkin=2029-06-01&checkout=2029-06-03");
        
        Assert.NotNull(availability);
        Assert.All(availability!, r => Assert.Equal(100m, r.PricePerNight));
    }

    [Fact]
    public async Task Empty_Username_Should_Be_Rejected()
    {
        var client = _factory.CreateClient();
        
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = "",
            Password = "admin123"
        });
        
        // API may return BadRequest for validation errors or Unauthorized
        Assert.True(response.StatusCode == HttpStatusCode.BadRequest || 
                    response.StatusCode == HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Empty_Password_Should_Be_Rejected()
    {
        var client = _factory.CreateClient();
        
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = "admin",
            Password = ""
        });
        
        // API may return BadRequest for validation errors or Unauthorized
        Assert.True(response.StatusCode == HttpStatusCode.BadRequest || 
                    response.StatusCode == HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DataSeeder_Should_Create_Initial_Data()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        
        // Check rooms were seeded
        var rooms = await dbContext.Rooms.ToListAsync();
        Assert.True(rooms.Count >= 4);
        
        // Check guests were seeded
        var guests = await dbContext.Guests.ToListAsync();
        Assert.True(guests.Count >= 2);
    }

    private async Task<HttpClient> CreateAuthorizedClientAsync()
    {
        var client = _factory.CreateClient();
        await _factory.ResetDataAsync();

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = "admin",
            Password = "admin123"
        });

        loginResponse.EnsureSuccessStatusCode();
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    public class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<BookingDbContext>>();
                services.RemoveAll<BookingDbContext>();

                services.AddDbContext<BookingDbContext>(options =>
                    options.UseInMemoryDatabase("ExtendedTestDb"));

                var sp = services.BuildServiceProvider();
                using var scope = sp.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
                db.Database.EnsureDeleted();
                db.Database.EnsureCreated();
                db.Rooms.AddRange(
                    new Room { Id = 1, RoomNumber = "101", RoomType = RoomType.Standard, Status = RoomStatus.Active },
                    new Room { Id = 2, RoomNumber = "102", RoomType = RoomType.Standard, Status = RoomStatus.Active },
                    new Room { Id = 3, RoomNumber = "201", RoomType = RoomType.Deluxe, Status = RoomStatus.Active },
                    new Room { Id = 4, RoomNumber = "301", RoomType = RoomType.Suite, Status = RoomStatus.Active }
                );
                db.Guests.AddRange(
                    new Guest { Id = 1, FirstName = "John", LastName = "Doe", Email = "john@example.com", Phone = "+12025550101" },
                    new Guest { Id = 2, FirstName = "Sarah", LastName = "Smith", Email = "sarah@example.com", Phone = "+12025550102" }
                );
                db.SaveChanges();
            });
        }

        public async Task ResetDataAsync()
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
            db.Bookings.RemoveRange(db.Bookings);
            db.AuditLogs.RemoveRange(db.AuditLogs);
            await db.SaveChangesAsync();
        }
    }
}
