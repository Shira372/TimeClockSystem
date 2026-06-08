using TimeClockApi.Domain.Enums;

namespace TimeClockApi.Application.Abstractions;

/// <summary>
/// An authoritative point in time plus its provenance.
/// </summary>
public readonly record struct AuthoritativeTime(DateTimeOffset UtcNow, TimeSource Source);

/// <summary>
/// Abstraction over the trusted time source. The whole point of the attendance
/// system is that timestamps are NOT taken from the client or trusted blindly from
/// the server — they come from here. Implementations fetch from an external time API
/// and degrade gracefully to the server clock, reporting which source was used.
/// </summary>
public interface ITimeProvider
{
    Task<AuthoritativeTime> GetUtcNowAsync(CancellationToken cancellationToken = default);
}
