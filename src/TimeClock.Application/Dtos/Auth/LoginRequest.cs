using System.ComponentModel.DataAnnotations;

namespace TimeClockApi.Application.Dtos.Auth;

public sealed record LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = null!;

    [Required]
    public string Password { get; init; } = null!;
}
