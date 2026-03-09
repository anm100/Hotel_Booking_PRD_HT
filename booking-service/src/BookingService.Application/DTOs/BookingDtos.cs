using System.ComponentModel.DataAnnotations;
using BookingService.Domain.Enums;

namespace BookingService.Application.DTOs;

public class CreateBookingRequest
{
    [Required]
    public int GuestId { get; set; }

    [Required]
    public int RoomId { get; set; }

    [Required]
    public DateTime CheckIn { get; set; }

    [Required]
    public DateTime CheckOut { get; set; }
}

public class UpdateBookingRequest
{
    public DateTime? CheckIn { get; set; }
    public DateTime? CheckOut { get; set; }
    public BookingStatus? Status { get; set; }
}

public class BookingResponse
{
    public int Id { get; set; }
    public int GuestId { get; set; }
    public int RoomId { get; set; }
    public DateTime CheckIn { get; set; }
    public DateTime CheckOut { get; set; }
    public BookingStatus Status { get; set; }
    public decimal TotalAmount { get; set; }
}
