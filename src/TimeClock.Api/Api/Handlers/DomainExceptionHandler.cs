using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TimeClockApi.Domain.Exceptions;

namespace TimeClockApi.Api.Handlers;

/// <summary>
/// Translates domain (business-rule) exceptions into RFC 7807 ProblemDetails with
/// HTTP 409. Unhandled exceptions fall through to the default handler (500).
/// </summary>
public sealed class DomainExceptionHandler : IExceptionHandler
{
    private readonly ILogger<DomainExceptionHandler> _logger;

    public DomainExceptionHandler(ILogger<DomainExceptionHandler> logger) => _logger = logger;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
            return false; // not ours — let the default 500 handler take it

        _logger.LogInformation("Domain rule violation: {Message}", domainException.Message);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Business rule violation",
            Detail = domainException.Message,
            Type = "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.10"
        };

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
