using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TimeClockApi.Application.Abstractions;
using TimeClockApi.Domain.Entities;
using TimeClockApi.Domain.Exceptions;
using TimeClockApi.Infrastructure.Persistence.Configurations;

namespace TimeClockApi.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    // SQL Server error numbers for unique-index / unique-constraint violations.
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    private readonly TimeClockDbContext _context;

    public UnitOfWork(TimeClockDbContext context) => _context = context;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsOpenEntryConflict(ex))
        {
            // Two concurrent clock-ins raced past the service-level check; the filtered
            // unique index rejected the second write. Surface it as the same domain rule
            // so the API returns a clean 409 instead of a 500.
            var employeeId = ex.Entries
                .Select(e => e.Entity)
                .OfType<TimeEntry>()
                .Select(e => e.EmployeeId)
                .FirstOrDefault() ?? "unknown";

            throw new AlreadyClockedInException(employeeId);
        }
    }

    private static bool IsOpenEntryConflict(DbUpdateException ex)
        => ex.InnerException is SqlException sql
           && sql.Number is UniqueIndexViolation or UniqueConstraintViolation
           && sql.Message.Contains(TimeEntryConfiguration.OpenEntryUniqueIndex, StringComparison.Ordinal);
}
