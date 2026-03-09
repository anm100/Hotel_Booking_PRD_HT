using BookingService.Application.DTOs;
using BookingService.Application.Interfaces;
using BookingService.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingService.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/rooms")]
public class RoomsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public RoomsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpGet("availability")]
    [ProducesResponseType(typeof(IReadOnlyList<AvailabilityResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<AvailabilityResponse>>> GetAvailability(
        [FromQuery] DateTime checkin,
        [FromQuery] DateTime checkout,
        [FromQuery] RoomType? roomType,
        CancellationToken cancellationToken)
    {
        var rooms = await _bookingService.GetAvailabilityAsync(checkin, checkout, roomType, cancellationToken);
        return Ok(rooms);
    }
}
