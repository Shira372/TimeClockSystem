using TimeClockApi.Domain.Enums;
using TimeClockApi.Domain.Exceptions;

namespace TimeClockApi.Domain.Entities;

/// <summary>
/// A single attendance record: a clock-in with an optional clock-out.
/// This is the aggregate root for attendance — all timing invariants are enforced
/// here so they cannot be bypassed by callers. Timestamps are always stored in UTC
/// and originate from the authoritative time provider, never from request input.
/// </summary>
public class TimeEntry
{
    public Guid Id { get; private set; }

    /// <summary>Identity user id of the employee who owns this entry.</summary>
    public string EmployeeId { get; private set; } = null!;

    public DateTimeOffset ClockInUtc { get; private set; }
    public TimeSource ClockInSource { get; private set; }

    public DateTimeOffset? ClockOutUtc { get; private set; }
    public TimeSource? ClockOutSource { get; private set; }

    /// <summary>True while the entry has no clock-out yet (the employee is on the clock).</summary>
    public bool IsOpen => ClockOutUtc is null;

    /// <summary>Worked duration once closed; null while still open.</summary>
    public TimeSpan? Duration => ClockOutUtc is null ? null : ClockOutUtc - ClockInUtc;

    // EF Core materialization constructor.
    private TimeEntry() { }

    private TimeEntry(string employeeId, DateTimeOffset clockInUtc, TimeSource source)
    {
        Id = Guid.NewGuid();
        EmployeeId = employeeId;
        ClockInUtc = clockInUtc;
        ClockInSource = source;
    }

    /// <summary>
    /// Opens a new attendance record. The caller (service) is responsible for
    /// guaranteeing the employee has no other open entry before calling this.
    /// </summary>
    public static TimeEntry Open(string employeeId, DateTimeOffset clockInUtc, TimeSource source)
    {
        if (string.IsNullOrWhiteSpace(employeeId))
            throw new ArgumentException("Employee id is required.", nameof(employeeId));

        return new TimeEntry(employeeId, clockInUtc, source);
    }

    /// <summary>
    /// Closes this entry with an authoritative clock-out timestamp.
    /// Enforces that the entry is open and that clock-out is after clock-in.
    /// </summary>
    public void Close(DateTimeOffset clockOutUtc, TimeSource source)
    {
        if (!IsOpen)
            throw new NotClockedInException(EmployeeId);

        if (clockOutUtc <= ClockInUtc)
            throw new InvalidClockOutTimeException();

        ClockOutUtc = clockOutUtc;
        ClockOutSource = source;
    }
}
