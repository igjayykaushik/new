using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using XyzEvents.Data;

namespace XyzEvents.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly AppDbContext _db;
    public EventsController(AppDbContext db) => _db = db;

    public record EventDto(string Title, string Description, string Location, DateTime EventDate, int MaxCapacity, bool IsPublished);

    [HttpGet]
    public async Task<IActionResult> GetEvents()
    {
        bool isPrivileged = User.IsInRole("SuperAdmin") || User.IsInRole("EventOrganiser");
        var query = _db.Events.AsQueryable();

        if (!isPrivileged)
            query = query.Where(e => e.IsPublished);

        return Ok(await query.OrderBy(e => e.EventDate).ToListAsync());
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,EventOrganiser")]
    public async Task<IActionResult> CreateEvent(EventDto dto)
    {
        var ev = new Event
        {
            Title = dto.Title,
            Description = dto.Description,
            Location = dto.Location,
            EventDate = dto.EventDate,
            MaxCapacity = dto.MaxCapacity,
            IsPublished = dto.IsPublished,
            OrganiserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!
        };

        _db.Events.Add(ev);
        await _db.SaveChangesAsync();
        return Ok(ev);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "SuperAdmin,EventOrganiser")]
    public async Task<IActionResult> UpdateEvent(int id, EventDto dto)
    {
        var ev = await _db.Events.FindAsync(id);
        if (ev == null) return NotFound();
        if (dto.MaxCapacity < ev.BookedCount)
            return BadRequest("Capacity cannot be lower than already booked seats.");

        ev.Title = dto.Title;
        ev.Description = dto.Description;
        ev.Location = dto.Location;
        ev.EventDate = dto.EventDate;
        ev.MaxCapacity = dto.MaxCapacity;
        ev.IsPublished = dto.IsPublished;

        await _db.SaveChangesAsync();
        return Ok(ev);
    }

    [HttpPatch("{id}/publish")]
    [Authorize(Roles = "SuperAdmin,EventOrganiser")]
    public async Task<IActionResult> TogglePublish(int id)
    {
        var ev = await _db.Events.FindAsync(id);
        if (ev == null) return NotFound();

        ev.IsPublished = !ev.IsPublished;
        await _db.SaveChangesAsync();
        return Ok(new { ev.Id, ev.IsPublished });
    }
}
