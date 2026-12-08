using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace XyzEvents.Data;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}

public class Event
{
    public int Id { get; set; }
    [Required] public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public int MaxCapacity { get; set; }
    public int BookedCount { get; set; } = 0;
    public bool IsPublished { get; set; } = false;
    public string OrganiserId { get; set; } = string.Empty;
}

public class Booking
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Event? Event { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
    public DateTime BookingDate { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Confirmed";
}

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Booking>()
            .HasIndex(b => new { b.EventId, b.UserId })
            .IsUnique()
            .HasFilter("[Status] = 'Confirmed'");
    }
}

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await context.Database.EnsureCreatedAsync();

        string[] roles = { "SuperAdmin", "EventOrganiser", "Participant" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        async Task CreateUser(string email, string name, string password, string role)
        {
            if (await userManager.FindByEmailAsync(email) == null)
            {
                var user = new ApplicationUser { UserName = email, Email = email, FullName = name, EmailConfirmed = true };
                await userManager.CreateAsync(user, password);
                await userManager.AddToRoleAsync(user, role);
            }
        }

        await CreateUser("admin@xyzevents.com", "System Admin", "Admin@123", "SuperAdmin");
        await CreateUser("organiser@xyzevents.com", "Lead Organiser", "Organiser@123", "EventOrganiser");
        await CreateUser("user@xyzevents.com", "Demo Participant", "User@123", "Participant");

        if (!await context.Events.AnyAsync())
        {
            var org = await userManager.FindByEmailAsync("organiser@xyzevents.com");
            context.Events.AddRange(
                new Event
                {
                    Title = ".NET Cloud Summit 2026",
                    Description = "Hands-on workshops on ASP.NET Core & Azure.",
                    Location = "Auditorium A / Hybrid",
                    EventDate = DateTime.UtcNow.AddDays(10),
                    MaxCapacity = 2,
                    IsPublished = true,
                    OrganiserId = org!.Id
                },
                new Event
                {
                    Title = "Annual Tech Hackathon",
                    Description = "24-hour coding sprint for internal teams.",
                    Location = "Innovation Lab",
                    EventDate = DateTime.UtcNow.AddDays(25),
                    MaxCapacity = 50,
                    IsPublished = false,
                    OrganiserId = org.Id
                }
            );
            await context.SaveChangesAsync();
        }
    }
}
