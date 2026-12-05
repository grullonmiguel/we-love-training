using System.Globalization;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;

namespace WeLoveTraining.Tests;

public class ScoreGridTests
{
    private static readonly DateOnly Week1 = new(2026, 11, 2);
    private static readonly DateOnly Week2 = new(2026, 11, 9);
    private static readonly DateOnly Week3 = new(2026, 11, 16);

    private static Dictionary<string, IReadOnlyList<(DateOnly WeekStart, string Value)>> History() => new()
    {
        ["energy"] = [(Week1, "2"), (Week2, "4"), (Week3, "5")],
        ["stress"] = [(Week3, "1"), (Week1, "7")], // 7 is not a 1 to 5 answer
    };

    [Fact]
    public void Build_has_a_row_per_scale_question_in_form_order()
    {
        var (_, rows) = ScoreGrid.Build(History(), 8);

        var scaleQuestions = CheckInQuestions.All.Where(q => q.Kind == AnswerKind.Scale).Select(q => q.Text);
        Assert.Equal(scaleQuestions, rows.Select(r => r.Question));
    }

    [Fact]
    public void Build_shows_the_latest_weeks_and_leaves_missing_answers_blank()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var (weeks, rows) = ScoreGrid.Build(History(), 2);

        Assert.Equal([Week2, Week3], weeks);
        Assert.Equal([4, 5], rows.Single(r => r.Question == "Energy level").Cells.Select(c => c.Score));

        var stress = rows.Single(r => r.Question == "Stress level").Cells;
        Assert.Equal([null, 1], stress.Select(c => c.Score));
        Assert.Equal("–", stress[0].Text);
        Assert.Equal("Stress level, week of Nov 9: no answer", stress[0].Description);
    }

    [Fact]
    public void Cells_get_darker_with_higher_numbers()
    {
        var shades = Enumerable.Range(1, 5).Select(s => new ScoreCell(Week1, s, string.Empty).Shade).ToList();

        Assert.Equal(shades.Order(), shades);
        Assert.InRange(shades[^1], 0.9, 1.0);
        Assert.Equal(0, new ScoreCell(Week1, null, string.Empty).Shade);
    }
}
