using TimeClockApi.Application.Dtos.Attendance;

namespace TimeClockApi.Application.Abstractions;

/// <summary>Use-cases for employee attendance. Orchestrates the time provider, repository and persistence.</summary>
public interface IAttendanceService
{
    /// <summary>Clocks the employee in. Throws if they already have an open entry.</summary>
    Task<TimeEntryDto> ClockInAsync(string employeeId, CancellationToken cancellationToken = default);

    /// <summary>Clocks the employee out. Throws if they have no open entry.</summary>
    Task<TimeEntryDto> ClockOutAsync(string employeeId, CancellationToken cancellationToken = default);

    /// <summary>Returns whether the employee is currently clocked in.</summary>
    Task<CurrentStatusDto> GetStatusAsync(string employeeId, CancellationToken cancellationToken = default);

    /// <summary>Returns the employee's attendance history, most recent first.</summary>
    Task<IReadOnlyList<TimeEntryDto>> GetHistoryAsync(
        string employeeId,
        DateTimeOffset? fromUtc = null,
        DateTimeOffset? toUtc = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns worked hours per UTC day, splitting shifts that cross midnight.</summary>
    Task<IReadOnlyList<DailySummaryDto>> GetDailySummaryAsync(
        string employeeId,
        DateTimeOffset? fromUtc = null,
        DateTimeOffset? toUtc = null,
        CancellationToken cancellationToken = default);
}
