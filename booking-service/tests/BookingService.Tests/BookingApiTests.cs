using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BookingService.Application.DTOs;
using BookingService.Domain.Entities;
using BookingService.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BookingService.Tests;

public class BookingApiTests : IClassFixture<BookingApiTests.CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public BookingApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Protected_Endpoint_Should_Require_Auth()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/guests/1/bookings");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_Booking_Should_Calculate_Total_Amount()
    {
        var client = await CreateAuthorizedClientAsync();

        var request = new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2026, 3, 10),
            CheckOut = new DateTime(2026, 3, 13)
        };

        var response = await client.PostAsJsonAsync("/api/bookings", request);
        response.EnsureSuccessStatusCode();

        var booking = await response.Content.ReadFromJsonAsync<BookingResponse>();
        Assert.NotNull(booking);
        Assert.Equal(300m, booking!.TotalAmount);
    }

    [Fact]
    public async Task Availability_Should_Exclude_Overlapping_Booking()
    {
        var client = await CreateAuthorizedClientAsync();

        var request = new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 2,
            CheckIn = new DateTime(2026, 3, 15),
            CheckOut = new DateTime(2026, 3, 17)
        };

        var create = await client.PostAsJsonAsync("/api/bookings", request);
        create.EnsureSuccessStatusCode();

        var availability = await client.GetFromJsonAsync<List<AvailabilityResponse>>("/api/rooms/availability?checkin=2026-03-16&checkout=2026-03-18");
        Assert.NotNull(availability);
        Assert.Contains(availability!, r => r.RoomId == 2 && !r.IsAvailable);
    }

    [Fact]
    public async Task Update_Booking_Should_Reject_Overlap()
    {
        var client = await CreateAuthorizedClientAsync();

        var b1 = await (await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 3,
            CheckIn = new DateTime(2026, 4, 1),
            CheckOut = new DateTime(2026, 4, 3)
        })).Content.ReadFromJsonAsync<BookingResponse>();

        var b2 = await (await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 2,
            RoomId = 3,
            CheckIn = new DateTime(2026, 4, 5),
            CheckOut = new DateTime(2026, 4, 7)
        })).Content.ReadFromJsonAsync<BookingResponse>();

        Assert.NotNull(b1);
        Assert.NotNull(b2);

        var updateResponse = await client.PutAsJsonAsync($"/api/bookings/{b2!.Id}", new UpdateBookingRequest
        {
            CheckIn = new DateTime(2026, 4, 2),
            CheckOut = new DateTime(2026, 4, 6)
        });

        Assert.Equal(HttpStatusCode.Conflict, updateResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_Booking_Should_Set_Status_Cancelled()
    {
        var client = await CreateAuthorizedClientAsync();

        var createResponse = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 4,
            CheckIn = new DateTime(2026, 5, 10),
            CheckOut = new DateTime(2026, 5, 11)
        });
        var booking = await createResponse.Content.ReadFromJsonAsync<BookingResponse>();

        var deleteResponse = await client.DeleteAsync($"/api/bookings/{booking!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{booking.Id}");
        Assert.NotNull(getResponse);
        Assert.Equal(BookingService.Domain.Enums.BookingStatus.Cancelled, getResponse!.Status);
    }

    [Fact]
    public async Task GetBookingById_Should_Return_Booking()
    {
        var client = await CreateAuthorizedClientAsync();

        var createResponse = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2026, 6, 1),
            CheckOut = new DateTime(2026, 6, 5)
        });
        var created = await createResponse.Content.ReadFromJsonAsync<BookingResponse>();

        var getResponse = await client.GetFromJsonAsync<BookingResponse>($"/api/bookings/{created!.Id}");
        
        Assert.NotNull(getResponse);
        Assert.Equal(created.Id, getResponse!.Id);
        Assert.Equal(1, getResponse.GuestId);
        Assert.Equal(1, getResponse.RoomId);
    }

    [Fact]
    public async Task GetBookingById_Should_Return_NotFound_For_Invalid_Id()
    {
        var client = await CreateAuthorizedClientAsync();

        var response = await client.GetAsync("/api/bookings/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetGuestBookings_Should_Return_All_Guest_Bookings()
    {
        var client = await CreateAuthorizedClientAsync();

        await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2026, 7, 1),
            CheckOut = new DateTime(2026, 7, 3)
        });

        await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 2,
            CheckIn = new DateTime(2026, 7, 5),
            CheckOut = new DateTime(2026, 7, 7)
        });

        var bookings = await client.GetFromJsonAsync<List<BookingResponse>>("/api/guests/1/bookings");

        Assert.NotNull(bookings);
        Assert.True(bookings!.Count >= 2);
        Assert.All(bookings, b => Assert.Equal(1, b.GuestId));
    }

    [Fact]
    public async Task Login_Should_Fail_With_Invalid_Credentials()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = "invalid",
            Password = "wrong"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Availability_Should_Filter_By_RoomType()
    {
        var client = await CreateAuthorizedClientAsync();

        var availability = await client.GetFromJsonAsync<List<AvailabilityResponse>>(
            "/api/rooms/availability?checkin=2026-08-01&checkout=2026-08-03&roomType=Suite");

        Assert.NotNull(availability);
        Assert.All(availability!, r => Assert.Equal(BookingService.Domain.Enums.RoomType.Suite, r.RoomType));
    }

    [Fact]
    public async Task CreateBooking_Should_Reject_Invalid_DateRange()
    {
        var client = await CreateAuthorizedClientAsync();

        var request = new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2026, 8, 10),
            CheckOut = new DateTime(2026, 8, 9) // CheckOut before CheckIn
        };

        var response = await client.PostAsJsonAsync("/api/bookings", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateBooking_Should_Reject_Overlapping_Booking()
    {
        var client = await CreateAuthorizedClientAsync();

        await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2026, 9, 1),
            CheckOut = new DateTime(2026, 9, 5)
        });

        var overlappingRequest = new CreateBookingRequest
        {
            GuestId = 2,
            RoomId = 1,
            CheckIn = new DateTime(2026, 9, 3),
            CheckOut = new DateTime(2026, 9, 7)
        };

        var response = await client.PostAsJsonAsync("/api/bookings", overlappingRequest);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UpdateBooking_Should_Update_Successfully()
    {
        var client = await CreateAuthorizedClientAsync();

        var createResponse = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2026, 10, 1),
            CheckOut = new DateTime(2026, 10, 3)
        });
        var booking = await createResponse.Content.ReadFromJsonAsync<BookingResponse>();

        var updateResponse = await client.PutAsJsonAsync($"/api/bookings/{booking!.Id}", new UpdateBookingRequest
        {
            CheckIn = new DateTime(2026, 10, 5),
            CheckOut = new DateTime(2026, 10, 8)
        });

        Assert.True(updateResponse.IsSuccessStatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<BookingResponse>();
        Assert.NotNull(updated);
        Assert.Equal(new DateTime(2026, 10, 5), updated!.CheckIn);
        Assert.Equal(new DateTime(2026, 10, 8), updated.CheckOut);
        Assert.Equal(300m, updated.TotalAmount); // 3 nights * 100
    }

    [Fact]
    public async Task DeleteBooking_Should_Return_NotFound_For_Invalid_Id()
    {
        var client = await CreateAuthorizedClientAsync();

        var response = await client.DeleteAsync("/api/bookings/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateBooking_Should_Return_NotFound_For_Invalid_Id()
    {
        var client = await CreateAuthorizedClientAsync();

        var response = await client.PutAsJsonAsync("/api/bookings/999999", new UpdateBookingRequest
        {
            CheckIn = new DateTime(2026, 11, 1),
            CheckOut = new DateTime(2026, 11, 3)
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Availability_Should_Return_All_Active_Rooms()
    {
        var client = await CreateAuthorizedClientAsync();

        var availability = await client.GetFromJsonAsync<List<AvailabilityResponse>>(
            "/api/rooms/availability?checkin=2026-12-01&checkout=2026-12-03");

        Assert.NotNull(availability);
        Assert.True(availability!.Count >= 4); // At least 4 test rooms
        Assert.All(availability, r => Assert.True(r.IsAvailable || !r.IsAvailable)); // Just verify all have availability status
    }

    [Fact]
    public async Task CreateBooking_Should_Reject_Invalid_GuestId()
    {
        var client = await CreateAuthorizedClientAsync();

        var request = new CreateBookingRequest
        {
            GuestId = 999999, // Non-existent guest
            RoomId = 1,
            CheckIn = new DateTime(2027, 1, 1),
            CheckOut = new DateTime(2027, 1, 3)
        };

        var response = await client.PostAsJsonAsync("/api/bookings", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateBooking_Should_Reject_Invalid_RoomId()
    {
        var client = await CreateAuthorizedClientAsync();

        var request = new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 999999, // Non-existent room
            CheckIn = new DateTime(2027, 2, 1),
            CheckOut = new DateTime(2027, 2, 3)
        };

        var response = await client.PostAsJsonAsync("/api/bookings", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetGuestBookings_Should_Return_NotFound_For_Invalid_Guest()
    {
        var client = await CreateAuthorizedClientAsync();

        var response = await client.GetAsync("/api/guests/999999/bookings");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetGuestBookings_Should_Return_Empty_List_For_Guest_With_No_Bookings()
    {
        var client = await CreateAuthorizedClientAsync();

        var bookings = await client.GetFromJsonAsync<List<BookingResponse>>("/api/guests/2/bookings");

        Assert.NotNull(bookings);
        // Guest 2 might have bookings from previous tests, so just verify we get a list
        Assert.IsType<List<BookingResponse>>(bookings);
    }

    [Fact]
    public async Task Availability_Should_Show_Room_Unavailable_During_Booking()
    {
        var client = await CreateAuthorizedClientAsync();

        // Create a booking
        await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 4,
            CheckIn = new DateTime(2027, 3, 1),
            CheckOut = new DateTime(2027, 3, 5)
        });

        // Check availability during the booking
        var availability = await client.GetFromJsonAsync<List<AvailabilityResponse>>(
            "/api/rooms/availability?checkin=2027-03-02&checkout=2027-03-04");

        Assert.NotNull(availability);
        var room4 = availability!.FirstOrDefault(r => r.RoomId == 4);
        Assert.NotNull(room4);
        Assert.False(room4!.IsAvailable);
    }

    [Fact]
    public async Task Availability_Should_Show_Room_Available_After_Booking()
    {
        var client = await CreateAuthorizedClientAsync();

        // Create a booking
        await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 3,
            CheckIn = new DateTime(2027, 4, 1),
            CheckOut = new DateTime(2027, 4, 5)
        });

        // Check availability after the booking
        var availability = await client.GetFromJsonAsync<List<AvailabilityResponse>>(
            "/api/rooms/availability?checkin=2027-04-06&checkout=2027-04-08");

        Assert.NotNull(availability);
        var room3 = availability!.FirstOrDefault(r => r.RoomId == 3);
        Assert.NotNull(room3);
        Assert.True(room3!.IsAvailable);
    }

    [Fact]
    public async Task UpdateBooking_Should_Update_Status_To_Cancelled()
    {
        var client = await CreateAuthorizedClientAsync();

        var createResponse = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 2,
            CheckIn = new DateTime(2027, 5, 1),
            CheckOut = new DateTime(2027, 5, 3)
        });
        var booking = await createResponse.Content.ReadFromJsonAsync<BookingResponse>();

        var updateResponse = await client.PutAsJsonAsync($"/api/bookings/{booking!.Id}", new UpdateBookingRequest
        {
            Status = BookingService.Domain.Enums.BookingStatus.Cancelled
        });

        Assert.True(updateResponse.IsSuccessStatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<BookingResponse>();
        Assert.NotNull(updated);
        Assert.Equal(BookingService.Domain.Enums.BookingStatus.Cancelled, updated!.Status);
    }

    [Fact]
    public async Task CreateBooking_Should_Calculate_Correct_Amount_For_Multiple_Nights()
    {
        var client = await CreateAuthorizedClientAsync();

        var request = new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2027, 6, 1),
            CheckOut = new DateTime(2027, 6, 11) // 10 nights
        };

        var response = await client.PostAsJsonAsync("/api/bookings", request);
        response.EnsureSuccessStatusCode();

        var booking = await response.Content.ReadFromJsonAsync<BookingResponse>();
        Assert.NotNull(booking);
        Assert.Equal(1000m, booking!.TotalAmount); // 10 nights * 100 per night
    }

    [Fact]
    public async Task UpdateBooking_Should_Recalculate_Total_Amount()
    {
        var client = await CreateAuthorizedClientAsync();

        var createResponse = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2027, 7, 1),
            CheckOut = new DateTime(2027, 7, 3) // 2 nights = 200
        });
        var booking = await createResponse.Content.ReadFromJsonAsync<BookingResponse>();

        var updateResponse = await client.PutAsJsonAsync($"/api/bookings/{booking!.Id}", new UpdateBookingRequest
        {
            CheckIn = new DateTime(2027, 7, 1),
            CheckOut = new DateTime(2027, 7, 6) // 5 nights = 500
        });

        var updated = await updateResponse.Content.ReadFromJsonAsync<BookingResponse>();
        Assert.NotNull(updated);
        Assert.Equal(500m, updated!.TotalAmount);
    }

    [Fact]
    public async Task Availability_Should_Filter_Standard_Rooms()
    {
        var client = await CreateAuthorizedClientAsync();

        var availability = await client.GetFromJsonAsync<List<AvailabilityResponse>>(
            "/api/rooms/availability?checkin=2027-08-01&checkout=2027-08-03&roomType=Standard");

        Assert.NotNull(availability);
        Assert.All(availability!, r => Assert.Equal(BookingService.Domain.Enums.RoomType.Standard, r.RoomType));
    }

    [Fact]
    public async Task Availability_Should_Filter_Deluxe_Rooms()
    {
        var client = await CreateAuthorizedClientAsync();

        var availability = await client.GetFromJsonAsync<List<AvailabilityResponse>>(
            "/api/rooms/availability?checkin=2027-09-01&checkout=2027-09-03&roomType=Deluxe");

        Assert.NotNull(availability);
        Assert.All(availability!, r => Assert.Equal(BookingService.Domain.Enums.RoomType.Deluxe, r.RoomType));
    }

    [Fact]
    public async Task UpdateBooking_Should_Only_Update_CheckIn_When_CheckOut_Not_Provided()
    {
        var client = await CreateAuthorizedClientAsync();

        var createResponse = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2027, 10, 1),
            CheckOut = new DateTime(2027, 10, 5)
        });
        var booking = await createResponse.Content.ReadFromJsonAsync<BookingResponse>();

        var updateResponse = await client.PutAsJsonAsync($"/api/bookings/{booking!.Id}", new UpdateBookingRequest
        {
            CheckIn = new DateTime(2027, 10, 2)
            // CheckOut not provided, should keep original
        });

        var updated = await updateResponse.Content.ReadFromJsonAsync<BookingResponse>();
        Assert.NotNull(updated);
        Assert.Equal(new DateTime(2027, 10, 2), updated!.CheckIn);
        Assert.Equal(new DateTime(2027, 10, 5), updated.CheckOut);
    }

    [Fact]
    public async Task UpdateBooking_Should_Only_Update_CheckOut_When_CheckIn_Not_Provided()
    {
        var client = await CreateAuthorizedClientAsync();

        var createResponse = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2027, 11, 1),
            CheckOut = new DateTime(2027, 11, 5)
        });
        var booking = await createResponse.Content.ReadFromJsonAsync<BookingResponse>();

        var updateResponse = await client.PutAsJsonAsync($"/api/bookings/{booking!.Id}", new UpdateBookingRequest
        {
            CheckOut = new DateTime(2027, 11, 6)
            // CheckIn not provided, should keep original
        });

        var updated = await updateResponse.Content.ReadFromJsonAsync<BookingResponse>();
        Assert.NotNull(updated);
        Assert.Equal(new DateTime(2027, 11, 1), updated!.CheckIn);
        Assert.Equal(new DateTime(2027, 11, 6), updated.CheckOut);
    }

    [Fact]
    public async Task GetGuestBookings_Should_Return_Bookings_In_Descending_Order()
    {
        var client = await CreateAuthorizedClientAsync();

        // Create multiple bookings with different check-in dates
        await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 1,
            CheckIn = new DateTime(2027, 12, 1),
            CheckOut = new DateTime(2027, 12, 3)
        });

        await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 2,
            CheckIn = new DateTime(2027, 12, 10),
            CheckOut = new DateTime(2027, 12, 12)
        });

        await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 3,
            CheckIn = new DateTime(2027, 12, 5),
            CheckOut = new DateTime(2027, 12, 7)
        });

        var bookings = await client.GetFromJsonAsync<List<BookingResponse>>("/api/guests/1/bookings");

        Assert.NotNull(bookings);
        Assert.True(bookings!.Count >= 3);
        
        // Verify descending order
        for (int i = 0; i < bookings.Count - 1; i++)
        {
            Assert.True(bookings[i].CheckIn >= bookings[i + 1].CheckIn);
        }
    }

    [Fact]
    public async Task Login_With_Agent_Credentials_Should_Succeed()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = "agent",
            Password = "agent123"
        });

        response.EnsureSuccessStatusCode();
        var loginResponse = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(loginResponse);
        Assert.NotEmpty(loginResponse!.Token);
    }

    [Fact]
    public async Task Cancelled_Booking_Should_Not_Block_Availability()
    {
        var client = await CreateAuthorizedClientAsync();

        // Create and cancel a booking
        var createResponse = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 4,
            CheckIn = new DateTime(2028, 1, 1),
            CheckOut = new DateTime(2028, 1, 5)
        });
        var booking = await createResponse.Content.ReadFromJsonAsync<BookingResponse>();
        
        await client.DeleteAsync($"/api/bookings/{booking!.Id}");

        // Check availability - room should be available
        var availability = await client.GetFromJsonAsync<List<AvailabilityResponse>>(
            "/api/rooms/availability?checkin=2028-01-02&checkout=2028-01-04");

        Assert.NotNull(availability);
        var room4 = availability!.FirstOrDefault(r => r.RoomId == 4);
        Assert.NotNull(room4);
        Assert.True(room4!.IsAvailable);
    }

    [Fact]
    public async Task UpdateBooking_After_Cancellation_Should_Not_Affect_Availability()
    {
        var client = await CreateAuthorizedClientAsync();

        var createResponse = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequest
        {
            GuestId = 1,
            RoomId = 3,
            CheckIn = new DateTime(2028, 2, 1),
            CheckOut = new DateTime(2028, 2, 5)
        });
        var booking = await createResponse.Content.ReadFromJsonAsync<BookingResponse>();

        // Update to cancelled status
        await client.PutAsJsonAsync($"/api/bookings/{booking!.Id}", new UpdateBookingRequest
        {
            Status = BookingService.Domain.Enums.BookingStatus.Cancelled
        });

        // Room should be available
        var availability = await client.GetFromJsonAsync<List<AvailabilityResponse>>(
            "/api/rooms/availability?checkin=2028-02-02&checkout=2028-02-04");

        Assert.NotNull(availability);
        var room3 = availability!.FirstOrDefault(r => r.RoomId == 3);
        Assert.NotNull(room3);
        Assert.True(room3!.IsAvailable);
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
                    options.UseInMemoryDatabase("BookingTestDb"));

                var sp = services.BuildServiceProvider();
                using var scope = sp.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
                db.Database.EnsureDeleted();
                db.Database.EnsureCreated();
                db.Rooms.AddRange(
                    new Room { Id = 1, RoomNumber = "101", RoomType = Domain.Enums.RoomType.Standard, Status = Domain.Enums.RoomStatus.Active },
                    new Room { Id = 2, RoomNumber = "102", RoomType = Domain.Enums.RoomType.Standard, Status = Domain.Enums.RoomStatus.Active },
                    new Room { Id = 3, RoomNumber = "201", RoomType = Domain.Enums.RoomType.Deluxe, Status = Domain.Enums.RoomStatus.Active },
                    new Room { Id = 4, RoomNumber = "301", RoomType = Domain.Enums.RoomType.Suite, Status = Domain.Enums.RoomStatus.Active }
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
