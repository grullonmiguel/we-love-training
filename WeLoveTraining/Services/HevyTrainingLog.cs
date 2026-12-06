using System.Globalization;
using Dapper;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services;

/// <summary>
/// Her workouts as synced from Hevy (see <see cref="HevySync"/>). Warm-up sets and sets without a weight and reps are left
/// out (they add nothing to strength or volume), but their workout still counts as a session. Weights in lbs.
/// </summary>
public sealed class HevyTrainingLog(IDatabase database) : ITrainingLog
{
    private const double LbsPerKg = 2.20462262185;

    public bool IsSample => false;

    public IReadOnlyList<Workout> Workouts(DateOnly from, DateOnly to)
    {
        using var connection = database.Open();
        var rows = connection.Query<(string Id, string StartTime, string? Title, string? Muscle, double? Kg, double? Reps)>(
            """
            SELECT w.id, w.start_time, s.title, t.primary_muscle_group, s.weight_kg, s.reps
            FROM hevy_workouts w
            LEFT JOIN hevy_sets s ON s.workout_id = w.id AND s.set_type <> 'warmup' AND s.weight_kg IS NOT NULL AND s.reps IS NOT NULL
            LEFT JOIN hevy_exercise_templates t ON t.id = s.exercise_template_id
            WHERE w.start_time >= @start AND w.start_time < @end
            ORDER BY w.start_time, s.exercise_index, s.set_index;
            """,
            new { start = UtcStartOf(from), end = UtcStartOf(to.AddDays(1)) });

        // Hevy stores kg; she most likely logs lbs, so round off the conversion's noise (45 lbs, not 44.99).
        return rows
            .GroupBy(r => (r.Id, r.StartTime))
            .Select(g => new Workout(
                DateOnly.FromDateTime(DateTime.Parse(g.Key.StartTime, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal).ToLocalTime()),
                g.Where(r => r.Title is not null)
                    .Select(r => new WorkoutSet(r.Title!, MuscleGroup(r.Muscle), Math.Round(r.Kg!.Value * LbsPerKg, 1), (int)Math.Round(r.Reps!.Value)))
                    .ToList()))
            .ToList();
    }

    /// <summary>Hevy's "lower_back" as "Lower back"; an exercise not in the synced list as "Other".</summary>
    public static string MuscleGroup(string? hevyName) =>
        string.IsNullOrWhiteSpace(hevyName)
            ? "Other"
            : char.ToUpperInvariant(hevyName[0]) + hevyName[1..].Replace('_', ' ');

    /// <summary>Her local midnight as the UTC text start_time is stored in, so a late-evening workout lands on her day.</summary>
    public static string UtcStartOf(DateOnly day) =>
        day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
}
