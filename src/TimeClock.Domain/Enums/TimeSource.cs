namespace TimeClockApi.Domain.Enums;

/// <summary>
/// Provenance of a recorded timestamp. Lets us audit which clock-ins/outs were
/// stamped by the trusted external time service vs. the server fallback used when
/// that service was unavailable.
/// </summary>
public enum TimeSource
{
    /// <summary>Timestamp obtained from the authoritative external time API (verified).</summary>
    External = 0,

    /// <summary>Timestamp obtained from the server clock because the external API was unavailable (unverified).</summary>
    Fallback = 1
}
