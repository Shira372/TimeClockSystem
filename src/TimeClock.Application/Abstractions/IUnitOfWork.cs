namespace TimeClockApi.Application.Abstractions;

/// <summary>
/// Commits a unit of work. Keeps the persistence transaction boundary out of the
/// domain/services while still letting them control when changes are flushed.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
