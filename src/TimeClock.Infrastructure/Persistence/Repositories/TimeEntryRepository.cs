using Microsoft.EntityFrameworkCore;
using TimeClockApi.Application.Abstractions;
using TimeClockApi.Domain.Entities;

namespace TimeClockApi.Infrastructure.Persistence.Repositories;

public sealed class TimeEntryRepository : ITimeEntryRepository
{
    private readonly TimeClockDbContext _context;

    public TimeEntryRepository(TimeClockDbContext context) => _context = context;

    public Task<TimeEntry?> GetOpenEntryAsync(string employeeId, CancellationToken cancellationToken = default)
        => _context.TimeEntries
            .SingleOrDefaultAsync(e => e.EmployeeId == employeeId && e.ClockOutUtc == null, cancellationToken);

    public async Task<IReadOnlyList<TimeEntry>> GetForEmployeeAsync(
        string employeeId,
        DateTimeOffset? fromUtc = null,
        DateTimeOffset? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.TimeEntries
            .AsNoTracking()
            .Where(e => e.EmployeeId == employeeId);

        if (fromUtc is not null)
            query = query.Where(e => e.ClockInUtc >= fromUtc.Value);

        if (toUtc is not null)
            query = query.Where(e => e.ClockInUtc <= toUtc.Value);

        return await query
            .OrderByDescending(e => e.ClockInUtc)
            .ToListAsync(cancellationToken);
    }

    public void Add(TimeEntry entry) => _context.TimeEntries.Add(entry);
}
