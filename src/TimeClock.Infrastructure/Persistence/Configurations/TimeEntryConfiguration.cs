using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeClockApi.Domain.Entities;

namespace TimeClockApi.Infrastructure.Persistence.Configurations;

public sealed class TimeEntryConfiguration : IEntityTypeConfiguration<TimeEntry>
{
    /// <summary>Name of the filtered unique index guaranteeing one open entry per employee.</summary>
    public const string OpenEntryUniqueIndex = "UX_TimeEntries_OpenPerEmployee";

    public void Configure(EntityTypeBuilder<TimeEntry> builder)
    {
        builder.ToTable("TimeEntries");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.EmployeeId)
            .IsRequired()
            .HasMaxLength(450); // matches AspNetUsers.Id length for a clean FK/index

        builder.Property(e => e.ClockInUtc).IsRequired();
        builder.Property(e => e.ClockOutUtc);

        // Persist enums as readable strings rather than ints (auditable, migration-safe).
        builder.Property(e => e.ClockInSource)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(e => e.ClockOutSource)
            .HasConversion<string>()
            .HasMaxLength(16);

        // Lookup pattern: a given employee's entries ordered by time.
        builder.HasIndex(e => new { e.EmployeeId, e.ClockInUtc });

        // Enforce the core invariant at the database level: at most one OPEN entry
        // (ClockOutUtc IS NULL) per employee. A filtered unique index makes a race
        // that slips past the service impossible to persist.
        builder.HasIndex(e => e.EmployeeId)
            .IsUnique()
            .HasFilter("[ClockOutUtc] IS NULL")
            .HasDatabaseName(OpenEntryUniqueIndex);
    }
}
