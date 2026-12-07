using System.Globalization;
using WeLoveTraining.Helpers;

namespace WeLoveTraining.Tests;

public class WeeksTests
{
    [Theory]
    [InlineData(DayOfWeek.Monday, "2026-11-30")] // Saturday Dec 5 is in the week starting Monday Nov 30
    [InlineData(DayOfWeek.Saturday, "2026-12-05")] // the start day itself
    [InlineData(DayOfWeek.Sunday, "2026-11-29")]
    public void StartOf_goes_back_to_the_start_day(DayOfWeek firstDay, string expected)
    {
        Assert.Equal(DateOnly.Parse(expected, CultureInfo.InvariantCulture), Weeks.StartOf(new DateOnly(2026, 12, 5), firstDay));
    }

    [Fact]
    public void ProgramStatus_counts_down_the_weeks_left()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var start = new DateOnly(2026, 11, 2);

        Assert.Null(Weeks.ProgramStatus(start, 0, start));
        Assert.Equal("Starts Nov 2", Weeks.ProgramStatus(start, 4, start.AddDays(-1)));
        Assert.Equal("Week 1 of 4 · 3 weeks to go", Weeks.ProgramStatus(start, 4, start.AddDays(6)));
        Assert.Equal("Week 3 of 4 · 1 week to go", Weeks.ProgramStatus(start, 4, start.AddDays(14)));
        Assert.Equal("Week 4 of 4 · last week", Weeks.ProgramStatus(start, 4, start.AddDays(27)));
        Assert.Equal("4-week period done", Weeks.ProgramStatus(start, 4, start.AddDays(28)));
    }
}
