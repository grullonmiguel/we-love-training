namespace WeLoveTraining.Services.Interfaces;

/// <summary>One logged set: the exercise, its muscle group, the weight she chose and the reps.</summary>
public sealed record WorkoutSet(string Exercise, string MuscleGroup, double Lbs, int Reps);

/// <summary>One training session and its sets.</summary>
public sealed record Workout(DateOnly Date, IReadOnlyList<WorkoutSet> Sets);

/// <summary>Her logged workouts. Sample data (<see cref="IsSample"/>) until Hevy sync exists.</summary>
public interface ITrainingLog
{
    /// <summary>True while the workouts are made up for the layout; the page says so.</summary>
    bool IsSample { get; }

    /// <summary>Sessions from <paramref name="from"/> to <paramref name="to"/>, both included, oldest first.</summary>
    IReadOnlyList<Workout> Workouts(DateOnly from, DateOnly to);
}
