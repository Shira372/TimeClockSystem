namespace TimeClockApi.Tests.Infrastructure;

/// <summary>Test handler that returns a canned response (or throws) for any request.</summary>
internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

    private StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        => _responder = responder;

    public static StubHttpMessageHandler Returning(HttpResponseMessage response)
        => new(_ => response);

    public static StubHttpMessageHandler Throwing(Exception exception)
        => new(_ => throw exception);

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
        => Task.FromResult(_responder(request));
}
