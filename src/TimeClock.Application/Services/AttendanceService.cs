using Microsoft.Extensions.Logging;
using TimeClockApi.Application.Abstractions;
using TimeClockApi.Application.Dtos.Attendance;
using TimeClockApi.Domain.Entities;
using TimeClockApi.Domain.Exceptions;

namespace TimeClockApi.Application.Services;

/// <summary>
/// Coordinates the attendance use-cases. All timestamps are pulled from the
/// authoritative <see cref="ITimeProvider"/>; the domain entity enforces the rules.
/// </summary>
public sealed class AttendanceService : IAttendanceService
{
    private readonly ITimeEntryRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITimeProvider _timeProvider;
    private readonly ILogger<AttendanceService> _logger;

    public AttendanceService(
        ITimeEntryRepository repository,
        IUnitOfWork unitOfWork,
        ITimeProvider timeProvider,
        ILogger<AttendanceService> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<TimeEntryDto> ClockInAsync(string employeeId, CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetOpenEntryAsync(employeeId, cancellationToken);
        if (existing is not null)
            throw new AlreadyClockedInException(employeeId);

        var now = await _timeProvider.GetUtcNowAsync(cancellationToken);
        var entry = TimeEntry.Open(employeeId, now.UtcNow, now.Source);

        _repository.Add(entry);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Employee {EmployeeId} clocked in at {Time} (source: {Source}), entry {EntryId}.",
            employeeId, now.UtcNow, now.Source, entry.Id);

        return TimeEntryDto.FromEntity(entry);
    }

    public async Task<TimeEntryDto> ClockOutAsync(string employeeId, CancellationToken cancellationToken = default)
    {
        var entry = await _repository.GetOpenEntryAsync(employeeId, cancellationToken)
                    ?? throw new NotClockedInException(employeeId);

        var now = await _timeProvider.GetUtcNowAsync(cancellationToken);
        entry.Close(now.UtcNow, now.Source);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Employee {EmployeeId} clocked out at {Time} (source: {Source}), entry {EntryId}, duration {Duration}.",
            employeeId, now.UtcNow, now.Source, entry.Id, entry.Duration);

        return TimeEntryDto.FromEntity(entry);
    }

    public async Task<CurrentStatusDto> GetStatusAsync(string employeeId, CancellationToken cancellationToken = default)
    {
        var open = await _repository.GetOpenEntryAsync(employeeId, cancellationToken);
        return new CurrentStatusDto
        {
            IsClockedIn = open is not null,
            OpenEntry = open is null ? null : TimeEntryDto.FromEntity(open)
        };
    }

    public async Task<IReadOnlyList<TimeEntryDto>> GetHistoryAsync(
        string employeeId,
        DateTimeOffset? fromUtc = null,
        DateTimeOffset? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        var entries = await _repository.GetForEmployeeAsync(employeeId, fromUtc, toUtc, cancellationToken);
        return entries.Select(TimeEntryDto.FromEntity).ToList();
    }

    public async Task<IReadOnlyList<DailySummaryDto>> GetDailySummaryAsync(
        string employeeId,
        DateTimeOffset? fromUtc = null,
        DateTimeOffset? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        var entries = await _repository.GetForEmployeeAsync(employeeId, fromUtc, toUtc, cancellationToken);
        return DailySummaryCalculator.Build(entries);
    }
}
