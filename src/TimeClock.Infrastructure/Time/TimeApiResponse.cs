using System.Text.Json.Serialization;

namespace TimeClockApi.Infrastructure.Time;

/// <summary>
/// Shape of the timeapi.io "current time by zone" response. We only need the
/// ISO-8601 <see cref="DateTime"/>, which is local to the requested zone (UTC for us).
/// </summary>
public sealed class TimeApiResponse
{
    [JsonPropertyName("dateTime")]
    public string? DateTime { get; set; }

    [JsonPropertyName("timeZone")]
    public string? TimeZone { get; set; }
}
