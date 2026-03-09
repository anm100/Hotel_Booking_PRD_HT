using BookingService.Application.DTOs;
using BookingService.Application.Exceptions;
using BookingService.Application.Interfaces;
using BookingService.Domain.Entities;
using BookingService.Domain.Enums;
using BookingService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookingService.Infrastructure.Services;

public class BookingService : IBookingService
{
    private const decimal PricePerNight = 100m;
    private readonly BookingDbContext _dbContext;

    public BookingService(BookingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<AvailabilityResponse>> GetAvailabilityAsync(
        DateTime checkIn,
        DateTime checkOut,
        RoomType? roomType,
        CancellationToken cancellationToken = default)
    {
        ValidateDates(checkIn, checkOut);

        var roomsQuery = _dbContext.Rooms.Where(r => r.Status == RoomStatus.Active);
        if (roomType.HasValue)
        {
            roomsQuery = roomsQuery.Where(r => r.RoomType == roomType.Value);
        }

        var rooms = await roomsQuery.AsNoTracking().ToListAsync(cancellationToken);

        var bookedRoomIds = await _dbContext.Bookings
            .Where(b => b.Status == BookingStatus.Confirmed && checkIn < b.CheckOut && checkOut > b.CheckIn)
            .Select(b => b.RoomId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return rooms
            .Select(room => new AvailabilityResponse
            {
                RoomId = room.Id,
                RoomNumber = room.RoomNumber,
                RoomType = room.RoomType,
                PricePerNight = PricePerNight,
                IsAvailable = !bookedRoomIds.Contains(room.Id)
            })
            .ToList();
    }

    public async Task<BookingResponse> CreateBookingAsync(CreateBookingRequest request, string userId, CancellationToken cancellationToken = default)
    {
        ValidateDates(request.CheckIn, request.CheckOut);

        var guestExists = await _dbContext.Guests.AnyAsync(g => g.Id == request.GuestId, cancellationToken);
        if (!guestExists)
        {
            throw new ApiException("Guest not found.", 404);
        }

        var room = await _dbContext.Rooms.FirstOrDefaultAsync(r => r.Id == request.RoomId, cancellationToken);
        if (room is null || room.Status != RoomStatus.Active)
        {
            throw new ApiException("Room not found or unavailable.", 404);
        }

        var hasOverlap = await HasOverlapAsync(request.RoomId, request.CheckIn, request.CheckOut, null, cancellationToken);
        if (hasOverlap)
        {
            throw new ApiException("Room is not available for the selected dates.", 409);
        }

        var nights = (request.CheckOut.Date - request.CheckIn.Date).Days;
        var booking = new Booking
        {
            GuestId = request.GuestId,
            RoomId = request.RoomId,
            CheckIn = request.CheckIn.Date,
            CheckOut = request.CheckOut.Date,
            Status = BookingStatus.Confirmed,
            TotalAmount = nights * PricePerNight
        };

        _dbContext.Bookings.Add(booking);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await AddAuditAsync("BookingCreated", nameof(Booking), booking.Id.ToString(), userId, cancellationToken);

        return ToResponse(booking);
    }

    public async Task<BookingResponse> GetBookingAsync(int id, CancellationToken cancellationToken = default)
    {
        var booking = await _dbContext.Bookings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (booking is null)
        {
            throw new ApiException("Booking not found.", 404);
        }

        return ToResponse(booking);
    }

    public async Task<BookingResponse> UpdateBookingAsync(int id, UpdateBookingRequest request, string userId, CancellationToken cancellationToken = default)
    {
        var booking = await _dbContext.Bookings.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (booking is null)
        {
            throw new ApiException("Booking not found.", 404);
        }

        var updatedCheckIn = request.CheckIn?.Date ?? booking.CheckIn;
        var updatedCheckOut = request.CheckOut?.Date ?? booking.CheckOut;

        ValidateDates(updatedCheckIn, updatedCheckOut);

        var hasOverlap = await HasOverlapAsync(booking.RoomId, updatedCheckIn, updatedCheckOut, booking.Id, cancellationToken);
        if (hasOverlap)
        {
            throw new ApiException("Room is not available for the selected dates.", 409);
        }

        booking.CheckIn = updatedCheckIn;
        booking.CheckOut = updatedCheckOut;
        booking.Status = request.Status ?? booking.Status;
        booking.TotalAmount = (updatedCheckOut - updatedCheckIn).Days * PricePerNight;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await AddAuditAsync("BookingUpdated", nameof(Booking), booking.Id.ToString(), userId, cancellationToken);

        return ToResponse(booking);
    }

    public async Task CancelBookingAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var booking = await _dbContext.Bookings.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (booking is null)
        {
            throw new ApiException("Booking not found.", 404);
        }

        booking.Status = BookingStatus.Cancelled;
        await _dbContext.SaveChangesAsync(cancellationToken);
        await AddAuditAsync("BookingCancelled", nameof(Booking), booking.Id.ToString(), userId, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingResponse>> GetGuestBookingsAsync(int guestId, CancellationToken cancellationToken = default)
    {
        var guestExists = await _dbContext.Guests.AnyAsync(g => g.Id == guestId, cancellationToken);
        if (!guestExists)
        {
            throw new ApiException("Guest not found.", 404);
        }

        var bookings = await _dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.GuestId == guestId)
            .OrderByDescending(b => b.CheckIn)
            .ToListAsync(cancellationToken);

        return bookings.Select(ToResponse).ToList();
    }

    private async Task<bool> HasOverlapAsync(int roomId, DateTime checkIn, DateTime checkOut, int? bookingIdToExclude, CancellationToken cancellationToken)
    {
        return await _dbContext.Bookings.AnyAsync(b =>
            b.RoomId == roomId
            && b.Status == BookingStatus.Confirmed
            && (!bookingIdToExclude.HasValue || b.Id != bookingIdToExclude)
            && checkIn < b.CheckOut
            && checkOut > b.CheckIn,
            cancellationToken);
    }

    private async Task AddAuditAsync(string action, string entityType, string entityId, string userId, CancellationToken cancellationToken)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            UserId = string.IsNullOrWhiteSpace(userId) ? "system" : userId,
            Timestamp = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static void ValidateDates(DateTime checkIn, DateTime checkOut)
    {
        if (checkOut.Date <= checkIn.Date)
        {
            throw new ApiException("CheckOut must be later than CheckIn.", 400);
        }
    }

    private static BookingResponse ToResponse(Booking booking)
    {
        return new BookingResponse
        {
            Id = booking.Id,
            GuestId = booking.GuestId,
            RoomId = booking.RoomId,
            CheckIn = booking.CheckIn,
            CheckOut = booking.CheckOut,
            Status = booking.Status,
            TotalAmount = booking.TotalAmount
        };
    }
}
