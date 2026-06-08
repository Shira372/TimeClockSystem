using TimeClockApi.Domain.Entities;

namespace TimeClockApi.Application.Dtos.Attendance;

/// <summary>Read model for a single attendance record.</summary>
public sealed record TimeEntryDto
{
    public required Guid Id { get; init; }
    public required DateTimeOffset ClockInUtc { get; init; }
    public required string ClockInSource { get; init; }
    public DateTimeOffset? ClockOutUtc { get; init; }
    public string? ClockOutSource { get; init; }
    public required bool IsOpen { get; init; }
    public double? DurationSeconds { get; init; }

    public static TimeEntryDto FromEntity(TimeEntry e) => new()
    {
        Id = e.Id,
        ClockInUtc = e.ClockInUtc,
        ClockInSource = e.ClockInSource.ToString(),
        ClockOutUtc = e.ClockOutUtc,
        ClockOutSource = e.ClockOutSource?.ToString(),
        IsOpen = e.IsOpen,
        DurationSeconds = e.Duration?.TotalSeconds
    };
}
