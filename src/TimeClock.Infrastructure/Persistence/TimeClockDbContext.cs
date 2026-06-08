using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TimeClockApi.Domain.Entities;
using TimeClockApi.Infrastructure.Identity;

namespace TimeClockApi.Infrastructure.Persistence;

/// <summary>
/// EF Core context. Inherits the Identity schema (AspNetUsers/Roles/...) and adds
/// the attendance tables. Entity configurations are applied from this assembly.
/// </summary>
public class TimeClockDbContext : IdentityDbContext<ApplicationUser>
{
    public TimeClockDbContext(DbContextOptions<TimeClockDbContext> options) : base(options) { }

    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(TimeClockDbContext).Assembly);
    }
}
