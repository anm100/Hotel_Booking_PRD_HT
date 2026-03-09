using BookingService.Application.DTOs;
using BookingService.Domain.Enums;

namespace BookingService.Application.Interfaces;

public interface IBookingService
{
    Task<IReadOnlyList<AvailabilityResponse>> GetAvailabilityAsync(DateTime checkIn, DateTime checkOut, RoomType? roomType, CancellationToken cancellationToken = default);
    Task<BookingResponse> CreateBookingAsync(CreateBookingRequest request, string userId, CancellationToken cancellationToken = default);
    Task<BookingResponse> GetBookingAsync(int id, CancellationToken cancellationToken = default);
    Task<BookingResponse> UpdateBookingAsync(int id, UpdateBookingRequest request, string userId, CancellationToken cancellationToken = default);
    Task CancelBookingAsync(int id, string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookingResponse>> GetGuestBookingsAsync(int guestId, CancellationToken cancellationToken = default);
}
