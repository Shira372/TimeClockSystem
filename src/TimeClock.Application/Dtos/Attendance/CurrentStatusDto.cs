namespace TimeClockApi.Application.Dtos.Attendance;

/// <summary>Whether the employee is currently on the clock, plus the open entry if so.</summary>
public sealed record CurrentStatusDto
{
    public required bool IsClockedIn { get; init; }
    public TimeEntryDto? OpenEntry { get; init; }
}
