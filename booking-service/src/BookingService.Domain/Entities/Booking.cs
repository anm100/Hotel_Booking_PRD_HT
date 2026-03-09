using BookingService.Domain.Enums;

namespace BookingService.Domain.Entities;

public class Booking
{
    public int Id { get; set; }
    public int GuestId { get; set; }
    public int RoomId { get; set; }
    public DateTime CheckIn { get; set; }
    public DateTime CheckOut { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
    public decimal TotalAmount { get; set; }

    public Guest? Guest { get; set; }
    public Room? Room { get; set; }
}
