namespace WeLoveTraining.Services.Interfaces;

/// <summary>Workouts and the exercise list synced from Hevy, kept in training.db. Saving again replaces, never duplicates.</summary>
public interface IHevyStore
{
    /// <summary>Adds each workout, or replaces the one with the same Hevy id (sets included), all or nothing.</summary>
    void SaveWorkouts(IEnumerable<HevyWorkout> workouts);

    /// <summary>Removes a workout deleted in Hevy, with its sets. Unknown ids are ignored.</summary>
    void DeleteWorkout(string id);

    /// <summary>Adds each exercise, or replaces the one with the same id.</summary>
    void SaveExerciseTemplates(IEnumerable<HevyExerciseTemplate> templates);

    /// <summary>Every saved exercise, by title.</summary>
    IReadOnlyList<HevyExerciseTemplate> ExerciseTemplates();

    /// <summary>When the last sync that finished started; null before the first one.</summary>
    DateTimeOffset? LastSync();

    void SetLastSync(DateTimeOffset startedAt);
}
