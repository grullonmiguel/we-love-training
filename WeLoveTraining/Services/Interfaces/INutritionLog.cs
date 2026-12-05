namespace WeLoveTraining.Services.Interfaces;

/// <summary>One logged day: calories, and protein, carbs and fat in grams.</summary>
public sealed record NutritionDay(DateOnly Date, double Calories, double Protein, double Carbs, double Fat);

/// <summary>Her logged food days. Sample data (<see cref="IsSample"/>) until the Cronometer import reads exports.</summary>
public interface INutritionLog
{
    /// <summary>True while the days are made up for the layout; the page says so.</summary>
    bool IsSample { get; }

    /// <summary>Logged days from <paramref name="from"/> to <paramref name="to"/>, both included, oldest first. Days she didn't log are missing.</summary>
    IReadOnlyList<NutritionDay> Days(DateOnly from, DateOnly to);
}
