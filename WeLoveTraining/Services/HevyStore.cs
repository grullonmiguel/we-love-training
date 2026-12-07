using System.Globalization;
using Dapper;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services;

public sealed class HevyStore(IDatabase database) : IHevyStore
{
    public void SaveWorkouts(IEnumerable<HevyWorkout> workouts)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        foreach (var workout in workouts)
        {
            // Sets are rewritten whole: Hevy sends the full workout, and sets may have been removed or reordered.
            connection.Execute("DELETE FROM hevy_sets WHERE workout_id = @Id;", new { workout.Id }, transaction);
            connection.Execute(
                """
                INSERT INTO hevy_workouts (id, routine_id, title, start_time, end_time, updated_at)
                VALUES (@Id, @RoutineId, @Title, @start, @end, @updated)
                ON CONFLICT (id) DO UPDATE SET routine_id = excluded.routine_id, title = excluded.title,
                    start_time = excluded.start_time, end_time = excluded.end_time, updated_at = excluded.updated_at;
                """,
                new { workout.Id, workout.RoutineId, workout.Title, start = Utc(workout.StartTime), end = Utc(workout.EndTime), updated = Utc(workout.UpdatedAt) },
                transaction);
            connection.Execute(
                """
                INSERT INTO hevy_sets (workout_id, exercise_index, set_index, exercise_template_id, title, set_type, weight_kg, reps, rpe)
                VALUES (@workoutId, @exerciseIndex, @setIndex, @templateId, @title, @type, @kg, @reps, @rpe);
                """,
                workout.Exercises.SelectMany((exercise, e) => exercise.Sets.Select((set, s) => new
                {
                    workoutId = workout.Id,
                    exerciseIndex = e,
                    setIndex = s,
                    templateId = exercise.ExerciseTemplateId,
                    title = exercise.Title,
                    type = set.Type,
                    kg = set.WeightKg,
                    reps = set.Reps,
                    rpe = set.Rpe,
                })),
                transaction);
        }

        transaction.Commit();
    }

    public void DeleteWorkout(string id)
    {
        using var connection = database.Open();
        connection.Execute("DELETE FROM hevy_workouts WHERE id = @id;", new { id });
    }

    public void SaveExerciseTemplates(IEnumerable<HevyExerciseTemplate> templates)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        connection.Execute(
            """
            INSERT INTO hevy_exercise_templates (id, title, type, primary_muscle_group, equipment, is_custom, thumbnail_url)
            VALUES (@Id, @Title, @Type, @PrimaryMuscleGroup, @Equipment, @IsCustom, @ThumbnailUrl)
            ON CONFLICT (id) DO UPDATE SET title = excluded.title, type = excluded.type,
                primary_muscle_group = excluded.primary_muscle_group, equipment = excluded.equipment, is_custom = excluded.is_custom,
                thumbnail_url = excluded.thumbnail_url;
            """,
            templates,
            transaction);
        transaction.Commit();
    }

    public IReadOnlyList<HevyExerciseTemplate> ExerciseTemplates()
    {
        using var connection = database.Open();
        return connection
            .Query<(string Id, string Title, string Type, string? Muscle, string? Equipment, long IsCustom, string? Thumbnail)>(
                "SELECT id, title, type, primary_muscle_group, equipment, is_custom, thumbnail_url FROM hevy_exercise_templates ORDER BY title;")
            .Select(r => new HevyExerciseTemplate(r.Id, r.Title, r.Type, r.Muscle, r.Equipment, r.IsCustom != 0, r.Thumbnail))
            .ToList();
    }

    public DateTimeOffset? LastSync()
    {
        using var connection = database.Open();
        var text = connection.QuerySingleOrDefault<string>("SELECT synced_at FROM syncs WHERE source = 'hevy';");
        return text is null ? null : DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);
    }

    public void SetLastSync(DateTimeOffset startedAt)
    {
        using var connection = database.Open();
        connection.Execute(
            "INSERT INTO syncs (source, synced_at) VALUES ('hevy', @at) ON CONFLICT (source) DO UPDATE SET synced_at = excluded.synced_at;",
            new { at = Utc(startedAt) });
    }

    // Sortable text, so start_time ranges compare as strings.
    private static string Utc(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
}
