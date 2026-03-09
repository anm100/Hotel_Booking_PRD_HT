using BookingService.Application.DTOs;
using BookingService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingService.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/guests")]
public class GuestsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public GuestsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpGet("{id:int}/bookings")]
    [ProducesResponseType(typeof(IReadOnlyList<BookingResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<BookingResponse>>> GetGuestBookings(int id, CancellationToken cancellationToken)
    {
        var bookings = await _bookingService.GetGuestBookingsAsync(id, cancellationToken);
        return Ok(bookings);
    }
}
