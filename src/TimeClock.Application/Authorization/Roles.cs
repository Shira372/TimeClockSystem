namespace TimeClockApi.Application.Authorization;

/// <summary>Application role names, used for seeding and [Authorize(Roles = ...)].</summary>
public static class Roles
{
    public const string Employee = "Employee";
    public const string Admin = "Admin";

    public static readonly IReadOnlyList<string> All = new[] { Employee, Admin };
}
