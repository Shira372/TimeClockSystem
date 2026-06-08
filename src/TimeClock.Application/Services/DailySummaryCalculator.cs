using TimeClockApi.Application.Dtos.Attendance;
using TimeClockApi.Domain.Entities;

namespace TimeClockApi.Application.Services;

/// <summary>
/// Aggregates worked hours per UTC calendar day, correctly handling shifts that span
/// midnight (or even multiple days) by splitting each entry at day boundaries.
/// Pure and side-effect free so it can be unit-tested in isolation.
/// </summary>
public static class DailySummaryCalculator
{
    public static IReadOnlyList<DailySummaryDto> Build(IEnumerable<TimeEntry> entries)
    {
        var hoursByDay = new Dictionary<DateOnly, double>();

        foreach (var entry in entries)
        {
            if (entry.ClockOutUtc is null)
                continue; // still open — not counted until closed

            var cursor = entry.ClockInUtc.UtcDateTime;
            var end = entry.ClockOutUtc.Value.UtcDateTime;

            // Walk the shift one calendar day at a time, crediting each day with only
            // the portion of the shift that fell within it.
            while (cursor < end)
            {
                var nextMidnight = cursor.Date.AddDays(1);
                var segmentEnd = end < nextMidnight ? end : nextMidnight;
                var day = DateOnly.FromDateTime(cursor);

                hoursByDay[day] = hoursByDay.GetValueOrDefault(day) + (segmentEnd - cursor).TotalHours;
                cursor = segmentEnd;
            }
        }

        return hoursByDay
            .OrderBy(kvp => kvp.Key)
            .Select(kvp => new DailySummaryDto { Date = kvp.Key, TotalHours = Math.Round(kvp.Value, 4) })
            .ToList();
    }
}
