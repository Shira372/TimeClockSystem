namespace TimeClockApi.Application.Dtos.Auth;

/// <summary>What the client receives after a successful register/login.</summary>
public sealed record AuthResponseDto
{
    public required string Token { get; init; }
    public required DateTimeOffset ExpiresAtUtc { get; init; }
    public required string Email { get; init; }
    public required string FullName { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }
}
