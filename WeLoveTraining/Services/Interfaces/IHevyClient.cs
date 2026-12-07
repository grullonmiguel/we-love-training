namespace WeLoveTraining.Services.Interfaces;

/// <summary>The account behind the key: whether it has Pro (the API needs it) and the unit she logs in.</summary>
public sealed record HevyUser(bool IsPro, string? WeightUnit);

/// <summary>A rep range on a routine set ("8–12"); either end can be missing.</summary>
public sealed record HevyRepRange(double? Start, double? End);

/// <summary>One set. Set type is normal, warmup, dropset or failure. Weights are always kg.</summary>
public sealed record HevySet(string Type, double? WeightKg, double? Reps, double? Rpe, double? DurationSeconds, HevyRepRange? RepRange);

/// <summary>An exercise in a workout or a routine. <see cref="RestSeconds"/> is only set on routines.</summary>
public sealed record HevyExercise(string Title, string ExerciseTemplateId, string? Notes, int? RestSeconds, int? SupersetId, IReadOnlyList<HevySet> Sets);

/// <summary>A logged workout. <see cref="RoutineId"/> names the routine it was started from, if any.</summary>
public sealed record HevyWorkout(
    string Id,
    string Title,
    string? RoutineId,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<HevyExercise> Exercises);

/// <summary>A routine as it is now in Hevy; Hevy keeps no older versions.</summary>
public sealed record HevyRoutine(string Id, string Title, int? FolderId, DateTimeOffset UpdatedAt, IReadOnlyList<HevyExercise> Exercises);

/// <summary>An exercise in Hevy's list (hers and Hevy's own). Ids are short strings or UUIDs.</summary>
public sealed record HevyExerciseTemplate(string Id, string Title, string Type, string? PrimaryMuscleGroup, string? Equipment, bool IsCustom, string? ThumbnailUrl = null);

/// <summary>A change since a time: <see cref="Type"/> "updated" carries the workout, "deleted" only its <see cref="Id"/>.</summary>
public sealed record HevyWorkoutEvent(string Type, HevyWorkout? Workout, string? Id);

/// <summary>One page of a list, with Hevy's JSON exactly as it came so the original can be kept.</summary>
public sealed record HevyPage<T>(int Page, int PageCount, IReadOnlyList<T> Items, string Json);

/// <summary>A Hevy failure, with a message she can read.</summary>
public sealed class HevyException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Reads from the Hevy API with her key. Every failure is a <see cref="HevyException"/>.</summary>
public interface IHevyClient
{
    Task<HevyUser> GetUserAsync(CancellationToken cancellationToken = default);

    /// <summary>Newest first, 10 per page (Hevy's maximum).</summary>
    Task<HevyPage<HevyWorkout>> GetWorkoutsAsync(int page, CancellationToken cancellationToken = default);

    /// <summary>Workouts changed or deleted after <paramref name="since"/>, 10 per page.</summary>
    Task<HevyPage<HevyWorkoutEvent>> GetWorkoutEventsAsync(DateTimeOffset since, int page, CancellationToken cancellationToken = default);

    /// <summary>10 per page.</summary>
    Task<HevyPage<HevyRoutine>> GetRoutinesAsync(int page, CancellationToken cancellationToken = default);

    /// <summary>100 per page.</summary>
    Task<HevyPage<HevyExerciseTemplate>> GetExerciseTemplatesAsync(int page, CancellationToken cancellationToken = default);
}
