using BookingService.Domain.Enums;

namespace BookingService.Application.DTOs;

public class AvailabilityResponse
{
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public RoomType RoomType { get; set; }
    public decimal PricePerNight { get; set; }
    public bool IsAvailable { get; set; }
}
