namespace TimeClockApi.Domain.Exceptions;

/// <summary>
/// Base type for all business-rule violations. These represent expected,
/// client-correctable conditions (HTTP 409/422) rather than server faults.
/// The API layer translates these into ProblemDetails responses.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
}

/// <summary>Raised when an employee tries to clock in while they already have an open entry.</summary>
public sealed class AlreadyClockedInException : DomainException
{
    public AlreadyClockedInException(string employeeId)
        : base($"Employee '{employeeId}' is already clocked in. Clock out before clocking in again.") { }
}

/// <summary>Raised when an employee tries to clock out without an open entry.</summary>
public sealed class NotClockedInException : DomainException
{
    public NotClockedInException(string employeeId)
        : base($"Employee '{employeeId}' is not currently clocked in.") { }
}

/// <summary>Raised when a clock-out timestamp is not strictly after the clock-in timestamp.</summary>
public sealed class InvalidClockOutTimeException : DomainException
{
    public InvalidClockOutTimeException()
        : base("Clock-out time must be after the clock-in time.") { }
}
