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
    public void ProgramStatus_names_the_week_and_its_type()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var start = new DateOnly(2026, 11, 2);
        const string types = "Intro, Carga , Carga,CHOQUE";

        Assert.Null(Weeks.ProgramStatus(null, types, start));
        Assert.Null(Weeks.ProgramStatus(start, " , ", start));
        Assert.Equal("Program starts Nov 2", Weeks.ProgramStatus(start, types, start.AddDays(-1)));
        Assert.Equal("Week 1 of 4 · Intro", Weeks.ProgramStatus(start, types, start.AddDays(6)));
        Assert.Equal("Week 4 of 4 · CHOQUE", Weeks.ProgramStatus(start, types, start.AddDays(27)));
        Assert.Equal("4-week program done", Weeks.ProgramStatus(start, types, start.AddDays(28)));
    }
}
