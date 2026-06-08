using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TimeClockApi.Application.Abstractions;
using TimeClockApi.Application.Services;
using TimeClockApi.Domain.Entities;
using TimeClockApi.Domain.Enums;
using TimeClockApi.Domain.Exceptions;
using Xunit;

namespace TimeClockApi.Tests.Application;

public class AttendanceServiceTests
{
    private readonly Mock<ITimeEntryRepository> _repository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ITimeProvider> _timeProvider = new();
    private readonly AttendanceService _sut;

    private static readonly DateTimeOffset Now = new(2026, 6, 4, 9, 0, 0, TimeSpan.Zero);

    public AttendanceServiceTests()
    {
        _sut = new AttendanceService(
            _repository.Object,
            _unitOfWork.Object,
            _timeProvider.Object,
            NullLogger<AttendanceService>.Instance);
    }

    private void ArrangeTime(DateTimeOffset at, TimeSource source = TimeSource.External)
        => _timeProvider
            .Setup(t => t.GetUtcNowAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthoritativeTime(at, source));

    [Fact]
    public async Task ClockIn_WhenNotClockedIn_AddsEntryAndCommits()
    {
        _repository.Setup(r => r.GetOpenEntryAsync("emp-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((TimeEntry?)null);
        ArrangeTime(Now, TimeSource.External);

        var dto = await _sut.ClockInAsync("emp-1");

        Assert.True(dto.IsOpen);
        Assert.Equal(Now, dto.ClockInUtc);
        Assert.Equal("External", dto.ClockInSource);
        _repository.Verify(r => r.Add(It.Is<TimeEntry>(e => e.EmployeeId == "emp-1" && e.IsOpen)), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ClockIn_WhenAlreadyClockedIn_ThrowsAndDoesNotPersist()
    {
        _repository.Setup(r => r.GetOpenEntryAsync("emp-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(TimeEntry.Open("emp-1", Now.AddHours(-1), TimeSource.External));

        await Assert.ThrowsAsync<AlreadyClockedInException>(() => _sut.ClockInAsync("emp-1"));

        _repository.Verify(r => r.Add(It.IsAny<TimeEntry>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ClockIn_PropagatesFallbackSource()
    {
        _repository.Setup(r => r.GetOpenEntryAsync("emp-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((TimeEntry?)null);
        ArrangeTime(Now, TimeSource.Fallback);

        var dto = await _sut.ClockInAsync("emp-1");

        Assert.Equal("Fallback", dto.ClockInSource);
    }

    [Fact]
    public async Task ClockOut_WhenClockedIn_ClosesEntryAndCommits()
    {
        var openEntry = TimeEntry.Open("emp-1", Now, TimeSource.External);
        _repository.Setup(r => r.GetOpenEntryAsync("emp-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(openEntry);
        ArrangeTime(Now.AddHours(8), TimeSource.External);

        var dto = await _sut.ClockOutAsync("emp-1");

        Assert.False(dto.IsOpen);
        Assert.Equal(Now.AddHours(8), dto.ClockOutUtc);
        Assert.Equal(TimeSpan.FromHours(8).TotalSeconds, dto.DurationSeconds);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ClockOut_WhenNotClockedIn_ThrowsAndDoesNotPersist()
    {
        _repository.Setup(r => r.GetOpenEntryAsync("emp-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((TimeEntry?)null);

        await Assert.ThrowsAsync<NotClockedInException>(() => _sut.ClockOutAsync("emp-1"));

        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetStatus_WhenOpenEntryExists_ReportsClockedIn()
    {
        _repository.Setup(r => r.GetOpenEntryAsync("emp-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(TimeEntry.Open("emp-1", Now, TimeSource.External));

        var status = await _sut.GetStatusAsync("emp-1");

        Assert.True(status.IsClockedIn);
        Assert.NotNull(status.OpenEntry);
    }

    [Fact]
    public async Task GetStatus_WhenNoOpenEntry_ReportsNotClockedIn()
    {
        _repository.Setup(r => r.GetOpenEntryAsync("emp-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((TimeEntry?)null);

        var status = await _sut.GetStatusAsync("emp-1");

        Assert.False(status.IsClockedIn);
        Assert.Null(status.OpenEntry);
    }
}
