using TimeClockApi.Domain.Entities;

namespace TimeClockApi.Application.Abstractions;

/// <summary>
/// Persistence contract for <see cref="TimeEntry"/> aggregates. Defined in the
/// Application layer so the EF Core implementation in Infrastructure is a swappable detail.
/// </summary>
public interface ITimeEntryRepository
{
    /// <summary>Returns the employee's current open entry, or null if they are not clocked in.</summary>
    Task<TimeEntry?> GetOpenEntryAsync(string employeeId, CancellationToken cancellationToken = default);

    /// <summary>Returns the employee's entries, most recent first, optionally bounded by a UTC date range.</summary>
    Task<IReadOnlyList<TimeEntry>> GetForEmployeeAsync(
        string employeeId,
        DateTimeOffset? fromUtc = null,
        DateTimeOffset? toUtc = null,
        CancellationToken cancellationToken = default);

    void Add(TimeEntry entry);
}
