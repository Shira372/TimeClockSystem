namespace TimeClockApi.Application.Dtos.Attendance;

/// <summary>
/// Total hours worked on a single (UTC) calendar day. A shift that crosses midnight
/// is split so each day is credited only with the hours actually worked within it.
/// </summary>
public sealed record DailySummaryDto
{
    public required DateOnly Date { get; init; }
    public required double TotalHours { get; init; }
}
