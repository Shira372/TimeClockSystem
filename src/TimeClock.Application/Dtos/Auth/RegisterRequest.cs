using System.ComponentModel.DataAnnotations;

namespace TimeClockApi.Application.Dtos.Auth;

public sealed record RegisterRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = null!;

    [Required, MinLength(2), MaxLength(120)]
    public string FullName { get; init; } = null!;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; init; } = null!;
}
