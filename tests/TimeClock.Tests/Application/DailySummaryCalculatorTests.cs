using TimeClockApi.Application.Services;
using TimeClockApi.Domain.Entities;
using TimeClockApi.Domain.Enums;
using Xunit;

namespace TimeClockApi.Tests.Application;

public class DailySummaryCalculatorTests
{
    private static TimeEntry Entry(DateTimeOffset clockIn, DateTimeOffset clockOut)
    {
        var e = TimeEntry.Open("emp-1", clockIn, TimeSource.External);
        e.Close(clockOut, TimeSource.External);
        return e;
    }

    [Fact]
    public void Build_SameDayShift_CreditsSingleDay()
    {
        var entries = new[]
        {
            Entry(new DateTimeOffset(2026, 6, 4, 9, 0, 0, TimeSpan.Zero),
                  new DateTimeOffset(2026, 6, 4, 17, 0, 0, TimeSpan.Zero))
        };

        var result = DailySummaryCalculator.Build(entries);

        var day = Assert.Single(result);
        Assert.Equal(new DateOnly(2026, 6, 4), day.Date);
        Assert.Equal(8.0, day.TotalHours);
    }

    [Fact]
    public void Build_ShiftCrossingMidnight_SplitsHoursAcrossTwoDays()
    {
        // 22:00 on Jun 4 -> 06:00 on Jun 5  => 2h on day one, 6h on day two
        var entries = new[]
        {
            Entry(new DateTimeOffset(2026, 6, 4, 22, 0, 0, TimeSpan.Zero),
                  new DateTimeOffset(2026, 6, 5, 6, 0, 0, TimeSpan.Zero))
        };

        var result = DailySummaryCalculator.Build(entries);

        Assert.Equal(2, result.Count);
        Assert.Equal(new DateOnly(2026, 6, 4), result[0].Date);
        Assert.Equal(2.0, result[0].TotalHours);
        Assert.Equal(new DateOnly(2026, 6, 5), result[1].Date);
        Assert.Equal(6.0, result[1].TotalHours);
    }

    [Fact]
    public void Build_MultiDayShift_CreditsEachDayInBetween()
    {
        // 23:00 Jun 4 -> 01:00 Jun 6 => 1h, 24h, 1h
        var entries = new[]
        {
            Entry(new DateTimeOffset(2026, 6, 4, 23, 0, 0, TimeSpan.Zero),
                  new DateTimeOffset(2026, 6, 6, 1, 0, 0, TimeSpan.Zero))
        };

        var result = DailySummaryCalculator.Build(entries);

        Assert.Equal(3, result.Count);
        Assert.Equal(1.0, result[0].TotalHours);
        Assert.Equal(24.0, result[1].TotalHours);
        Assert.Equal(1.0, result[2].TotalHours);
    }

    [Fact]
    public void Build_OpenEntry_IsExcluded()
    {
        var open = TimeEntry.Open("emp-1", new DateTimeOffset(2026, 6, 4, 9, 0, 0, TimeSpan.Zero), TimeSource.External);

        var result = DailySummaryCalculator.Build(new[] { open });

        Assert.Empty(result);
    }

    [Fact]
    public void Build_MultipleEntriesSameDay_AreSummed()
    {
        var entries = new[]
        {
            Entry(new DateTimeOffset(2026, 6, 4, 9, 0, 0, TimeSpan.Zero),
                  new DateTimeOffset(2026, 6, 4, 12, 0, 0, TimeSpan.Zero)),
            Entry(new DateTimeOffset(2026, 6, 4, 13, 0, 0, TimeSpan.Zero),
                  new DateTimeOffset(2026, 6, 4, 17, 0, 0, TimeSpan.Zero))
        };

        var result = DailySummaryCalculator.Build(entries);

        var day = Assert.Single(result);
        Assert.Equal(7.0, day.TotalHours);
    }
}
