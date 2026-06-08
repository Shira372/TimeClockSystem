using Microsoft.AspNetCore.Identity;

namespace TimeClockApi.Infrastructure.Identity;

/// <summary>
/// The authenticated employee account. Extends the Identity user with a display name.
/// The user's Id (string) is the EmployeeId referenced by attendance entries.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = null!;
}
