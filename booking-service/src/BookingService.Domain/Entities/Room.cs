using BookingService.Domain.Enums;

namespace BookingService.Domain.Entities;

public class Room
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public RoomType RoomType { get; set; }
    public RoomStatus Status { get; set; } = RoomStatus.Active;

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
