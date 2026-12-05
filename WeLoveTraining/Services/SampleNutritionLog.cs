using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services;

/// <summary>
/// Made-up food days so the Nutrition page can be laid out before Cronometer exports are read: about 1,750 kcal and 115 g of
/// protein a day with normal ups and downs, fat about 30% of calories, carbs the rest, and now and then a day not logged.
/// Today is left out, as it isn't over. Seeded by the day, so the page doesn't change between visits. Replace with the
/// Cronometer log in ServiceCollectionExtensions.
/// </summary>
public sealed class SampleNutritionLog : INutritionLog
{
    public bool IsSample => true;

    public IReadOnlyList<NutritionDay> Days(DateOnly from, DateOnly to)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var days = new List<NutritionDay>();
        for (var day = from; day <= to && day < today; day = day.AddDays(1))
        {
            var random = new Random(day.DayNumber * 7919);
            if (random.NextDouble() < 0.06)
            {
                continue; // not logged
            }

            // Weekends run a little higher, as they tend to.
            var weekend = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 250 : 0;
            var calories = Math.Round(1650 + weekend + (random.NextDouble() * 300));
            var protein = Math.Round(95 + (random.NextDouble() * 40));
            var fat = Math.Round(calories * 0.3 / 9);
            var carbs = Math.Round(Math.Max(0, calories - (protein * 4) - (fat * 9)) / 4);
            days.Add(new NutritionDay(day, calories, protein, carbs, fat));
        }

        return days;
    }
}
