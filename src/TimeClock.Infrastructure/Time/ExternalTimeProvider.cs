using System.Globalization;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TimeClockApi.Application.Abstractions;
using TimeClockApi.Domain.Enums;

namespace TimeClockApi.Infrastructure.Time;

/// <summary>
/// Fetches authoritative UTC time from timeapi.io over a resilience-wrapped HttpClient
/// (timeout + retry + circuit breaker, configured at registration).
///
/// Critical behaviour: this method NEVER throws. If the external service is slow,
/// rate-limited, or down — and the resilience pipeline gives up — we fall back to the
/// server clock and tag the result as <see cref="TimeSource.Fallback"/> so the
/// timestamp's reduced trust level is recorded and auditable. Availability of the
/// clock-in action outranks perfect time provenance.
/// </summary>
public sealed class ExternalTimeProvider : ITimeProvider
{
    private readonly HttpClient _httpClient;
    private readonly TimeApiOptions _options;
    private readonly ILogger<ExternalTimeProvider> _logger;

    public ExternalTimeProvider(
        HttpClient httpClient,
        IOptions<TimeApiOptions> options,
        ILogger<ExternalTimeProvider> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<AuthoritativeTime> GetUtcNowAsync(CancellationToken cancellationToken = default)
    {
        var requestUri = $"/api/time/current/zone?timeZone={Uri.EscapeDataString(_options.TimeZone)}";

        try
        {
            var payload = await _httpClient.GetFromJsonAsync<TimeApiResponse>(requestUri, cancellationToken);

            if (payload?.DateTime is { Length: > 0 } raw &&
                DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                // The requested zone is UTC, so the returned wall-clock time IS UTC.
                var utc = new DateTimeOffset(DateTime.SpecifyKind(parsed, DateTimeKind.Utc));
                return new AuthoritativeTime(utc, TimeSource.External);
            }

            _logger.LogWarning(
                "Time API returned an unparseable payload (dateTime: '{DateTime}'). Falling back to server clock.",
                payload?.DateTime);
        }
        catch (Exception ex)
        {
            // Resilience pipeline exhausted (timeout / open circuit / network / non-success status).
            _logger.LogWarning(ex,
                "Time API unavailable; falling back to server clock. Entry will be marked as {Source}.",
                TimeSource.Fallback);
        }

        return new AuthoritativeTime(DateTimeOffset.UtcNow, TimeSource.Fallback);
    }
}
