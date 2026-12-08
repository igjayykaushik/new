using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using XyzEvents.Data;

namespace XyzEvents.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _db;
    public BookingsController(AppDbContext db) => _db = db;

    [HttpPost("{eventId}")]
    [Authorize(Roles = "Participant")]
    public async Task<IActionResult> BookEvent(int eventId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var ev = await _db.Events.FindAsync(eventId);

        if (ev == null || !ev.IsPublished) return NotFound("Event not found or unpublished.");
        if (ev.BookedCount >= ev.MaxCapacity) return BadRequest("Event is sold out (capacity reached).");

        bool duplicate = await _db.Bookings
            .AnyAsync(b => b.EventId == eventId && b.UserId == userId && b.Status == "Confirmed");
        if (duplicate) return Conflict("Duplicate registration blocked: You are already booked for this event.");

        var booking = new Booking { EventId = eventId, UserId = userId, Status = "Confirmed" };
        ev.BookedCount += 1;

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();

        return Ok(new { Message = "Seat reserved successfully!", BookingId = booking.Id });
    }

    [HttpPut("{bookingId}/cancel")]
    [Authorize(Roles = "Participant")]
    public async Task<IActionResult> CancelBooking(int bookingId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var booking = await _db.Bookings.Include(b => b.Event)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId);

        if (booking == null) return NotFound("Booking not found.");
        if (booking.Status == "Cancelled") return BadRequest("Booking is already cancelled.");

        booking.Status = "Cancelled";
        if (booking.Event != null && booking.Event.BookedCount > 0)
            booking.Event.BookedCount -= 1;

        await _db.SaveChangesAsync();
        return Ok(new { Message = "Booking cancelled and seat released." });
    }

    [HttpGet("my-history")]
    [Authorize(Roles = "Participant")]
    public async Task<IActionResult> MyHistory()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var list = await _db.Bookings
            .Include(b => b.Event)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.BookingDate)
            .Select(b => new
            {
                b.Id,
                b.EventId,
                EventTitle = b.Event!.Title,
                EventDate = b.Event.EventDate,
                b.BookingDate,
                b.Status
            })
            .ToListAsync();

        return Ok(list);
    }
}
