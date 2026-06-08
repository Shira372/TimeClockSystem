using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using TimeClockApi.Application.Abstractions;
using TimeClockApi.Application.Authorization;
using TimeClockApi.Application.Dtos.Auth;
using TimeClockApi.Infrastructure.Identity;

namespace TimeClockApi.Infrastructure.Auth;

/// <summary>Register/login backed by ASP.NET Core Identity, returning signed JWTs.</summary>
public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _logger = logger;
    }

    public async Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
            return AuthResult.Failure("An account with this email already exists.");

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName
        };

        var created = await _userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return AuthResult.Failure(created.Errors.Select(e => e.Description).ToArray());

        await _userManager.AddToRoleAsync(user, Roles.Employee);

        _logger.LogInformation("Registered new employee {Email} ({UserId}).", user.Email, user.Id);
        return AuthResult.Success(await BuildResponseAsync(user));
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);

        // Same generic error whether the user is missing or the password is wrong (no account enumeration).
        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
            return AuthResult.Failure("Invalid email or password.");

        return AuthResult.Success(await BuildResponseAsync(user));
    }

    private async Task<AuthResponseDto> BuildResponseAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var token = _tokenService.Create(user.Id, user.Email!, roles);

        return new AuthResponseDto
        {
            Token = token.Token,
            ExpiresAtUtc = token.ExpiresAtUtc,
            Email = user.Email!,
            FullName = user.FullName,
            Roles = roles.ToList()
        };
    }
}
