namespace TimeClockApi.Application.Abstractions;

/// <summary>A signed JWT and the moment it expires (UTC).</summary>
public readonly record struct AccessToken(string Token, DateTimeOffset ExpiresAtUtc);

/// <summary>
/// Issues signed JWT access tokens. Implemented in Infrastructure using the
/// configured signing key/issuer/audience.
/// </summary>
public interface ITokenService
{
    AccessToken Create(string userId, string email, IEnumerable<string> roles);
}
