namespace TimeClockApi.Infrastructure.Time;

/// <summary>Configuration for the external time API (bound from the "TimeApi" section).</summary>
public sealed class TimeApiOptions
{
    public const string SectionName = "TimeApi";

    /// <summary>Base address of the time service.</summary>
    public string BaseUrl { get; set; } = "https://timeapi.io";

    /// <summary>IANA time zone to request. We ask for UTC and store UTC.</summary>
    public string TimeZone { get; set; } = "Etc/UTC";
}
