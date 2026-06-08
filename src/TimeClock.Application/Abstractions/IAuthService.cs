using TimeClockApi.Application.Dtos.Auth;

namespace TimeClockApi.Application.Abstractions;

/// <summary>Outcome of an auth operation — either a token payload or a list of failure reasons.</summary>
public sealed record AuthResult
{
    public bool Succeeded { get; private init; }
    public AuthResponseDto? Value { get; private init; }
    public IReadOnlyList<string> Errors { get; private init; } = Array.Empty<string>();

    public static AuthResult Success(AuthResponseDto value) => new() { Succeeded = true, Value = value };
    public static AuthResult Failure(params string[] errors) => new() { Succeeded = false, Errors = errors };
}

/// <summary>Registration and login. Implemented in Infrastructure using ASP.NET Core Identity.</summary>
public interface IAuthService
{
    Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}
