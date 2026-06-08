using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TimeClockApi.Domain.Enums;
using TimeClockApi.Infrastructure.Time;
using Xunit;

namespace TimeClockApi.Tests.Infrastructure;

public class ExternalTimeProviderTests
{
    private static ExternalTimeProvider CreateSut(StubHttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://timeapi.io") };
        var options = Options.Create(new TimeApiOptions { BaseUrl = "https://timeapi.io", TimeZone = "Etc/UTC" });
        return new ExternalTimeProvider(httpClient, options, NullLogger<ExternalTimeProvider>.Instance);
    }

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json")
    };

    [Fact]
    public async Task GetUtcNow_WhenApiReturnsValidTime_ReturnsExternalSource()
    {
        var handler = StubHttpMessageHandler.Returning(
            Json("""{ "dateTime": "2026-06-04T12:30:00", "timeZone": "Etc/UTC" }"""));
        var sut = CreateSut(handler);

        var result = await sut.GetUtcNowAsync();

        Assert.Equal(TimeSource.External, result.Source);
        Assert.Equal(new DateTimeOffset(2026, 6, 4, 12, 30, 0, TimeSpan.Zero), result.UtcNow);
    }

    [Fact]
    public async Task GetUtcNow_WhenApiReturnsError_FallsBackToServerClock()
    {
        var handler = StubHttpMessageHandler.Returning(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var sut = CreateSut(handler);

        var before = DateTimeOffset.UtcNow;
        var result = await sut.GetUtcNowAsync();
        var after = DateTimeOffset.UtcNow;

        Assert.Equal(TimeSource.Fallback, result.Source);
        Assert.InRange(result.UtcNow, before, after);
    }

    [Fact]
    public async Task GetUtcNow_WhenRequestThrows_FallsBackToServerClock()
    {
        var handler = StubHttpMessageHandler.Throwing(new HttpRequestException("connection refused"));
        var sut = CreateSut(handler);

        var result = await sut.GetUtcNowAsync();

        Assert.Equal(TimeSource.Fallback, result.Source);
    }

    [Fact]
    public async Task GetUtcNow_WhenPayloadIsUnparseable_FallsBackToServerClock()
    {
        var handler = StubHttpMessageHandler.Returning(
            Json("""{ "dateTime": "not-a-real-timestamp", "timeZone": "Etc/UTC" }"""));
        var sut = CreateSut(handler);

        var result = await sut.GetUtcNowAsync();

        Assert.Equal(TimeSource.Fallback, result.Source);
    }
}
