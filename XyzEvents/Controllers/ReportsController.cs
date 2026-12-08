using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using XyzEvents.Data;

namespace XyzEvents.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SuperAdmin,EventOrganiser")]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ReportsController(AppDbContext db) => _db = db;

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        var events = await _db.Events.ToListAsync();
        var totalBookings = await _db.Bookings.CountAsync(b => b.Status == "Confirmed");
        var cancelledBookings = await _db.Bookings.CountAsync(b => b.Status == "Cancelled");

        var eventBreakdown = events.Select(e => new
        {
            e.Id,
            e.Title,
            e.IsPublished,
            e.MaxCapacity,
            e.BookedCount,
            RemainingSeats = e.MaxCapacity - e.BookedCount,
            OccupancyPercent = e.MaxCapacity > 0 ? Math.Round((double)e.BookedCount / e.MaxCapacity * 100, 1) : 0
        });

        return Ok(new
        {
            TotalEvents = events.Count,
            PublishedEvents = events.Count(e => e.IsPublished),
            TotalConfirmedRegistrations = totalBookings,
            TotalCancellations = cancelledBookings,
            EventBreakdown = eventBreakdown
        });
    }

    [HttpGet("export-csv")]
    public async Task<IActionResult> ExportParticipantsCsv()
    {
        var rows = await _db.Bookings
            .Include(b => b.Event)
            .Include(b => b.User)
            .OrderBy(b => b.EventId)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("BookingId,EventTitle,ParticipantName,ParticipantEmail,Status,BookingDateUTC");
        foreach (var r in rows)
        {
            var title = (r.Event?.Title ?? "").Replace("\"", "\"\"");
            var name = (r.User?.FullName ?? "").Replace("\"", "\"\"");
            sb.AppendLine($"{r.Id},\"{title}\",\"{name}\",{r.User?.Email},{r.Status},{r.BookingDate:O}");
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "XYZ_Events_Report.csv");
    }
}
