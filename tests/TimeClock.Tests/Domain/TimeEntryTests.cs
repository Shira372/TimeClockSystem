using TimeClockApi.Domain.Entities;
using TimeClockApi.Domain.Enums;
using TimeClockApi.Domain.Exceptions;
using Xunit;

namespace TimeClockApi.Tests.Domain;

public class TimeEntryTests
{
    private static readonly DateTimeOffset ClockIn = new(2026, 6, 4, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Open_WithValidArguments_CreatesAnOpenEntry()
    {
        var entry = TimeEntry.Open("emp-1", ClockIn, TimeSource.External);

        Assert.Equal("emp-1", entry.EmployeeId);
        Assert.Equal(ClockIn, entry.ClockInUtc);
        Assert.Equal(TimeSource.External, entry.ClockInSource);
        Assert.True(entry.IsOpen);
        Assert.Null(entry.ClockOutUtc);
        Assert.Null(entry.Duration);
        Assert.NotEqual(Guid.Empty, entry.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Open_WithMissingEmployeeId_Throws(string? employeeId)
    {
        Assert.Throws<ArgumentException>(() => TimeEntry.Open(employeeId!, ClockIn, TimeSource.External));
    }

    [Fact]
    public void Close_WhenOpen_SetsClockOutSourceAndDuration()
    {
        var entry = TimeEntry.Open("emp-1", ClockIn, TimeSource.External);
        var clockOut = ClockIn.AddHours(8);

        entry.Close(clockOut, TimeSource.Fallback);

        Assert.False(entry.IsOpen);
        Assert.Equal(clockOut, entry.ClockOutUtc);
        Assert.Equal(TimeSource.Fallback, entry.ClockOutSource);
        Assert.Equal(TimeSpan.FromHours(8), entry.Duration);
    }

    [Fact]
    public void Close_WhenAlreadyClosed_ThrowsNotClockedIn()
    {
        var entry = TimeEntry.Open("emp-1", ClockIn, TimeSource.External);
        entry.Close(ClockIn.AddHours(8), TimeSource.External);

        Assert.Throws<NotClockedInException>(() => entry.Close(ClockIn.AddHours(9), TimeSource.External));
    }

    [Fact]
    public void Close_WhenClockOutBeforeClockIn_ThrowsInvalidClockOutTime()
    {
        var entry = TimeEntry.Open("emp-1", ClockIn, TimeSource.External);

        Assert.Throws<InvalidClockOutTimeException>(
            () => entry.Close(ClockIn.AddMinutes(-1), TimeSource.External));
    }

    [Fact]
    public void Close_WhenClockOutEqualsClockIn_ThrowsInvalidClockOutTime()
    {
        var entry = TimeEntry.Open("emp-1", ClockIn, TimeSource.External);

        Assert.Throws<InvalidClockOutTimeException>(() => entry.Close(ClockIn, TimeSource.External));
    }
}
