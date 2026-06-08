namespace TimeClockApi.Infrastructure.Auth;

/// <summary>JWT signing/validation settings (bound from the "Jwt" section).</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = null!;
    public string Audience { get; set; } = null!;

    /// <summary>Symmetric signing key. MUST be supplied via secrets/env in production, not committed.</summary>
    public string SigningKey { get; set; } = null!;

    public int ExpiryMinutes { get; set; } = 60;
}
