using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace TimeClockApi.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Returns the authenticated user's id (the EmployeeId) from the JWT.</summary>
    public static string GetUserId(this ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub)
           ?? throw new InvalidOperationException("Authenticated principal is missing a user id claim.");
}
