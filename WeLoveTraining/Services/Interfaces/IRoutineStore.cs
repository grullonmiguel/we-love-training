namespace WeLoveTraining.Services.Interfaces;

/// <summary>
/// The stretch of time a set of routines is followed: a name, the first day, and its length in weeks (0: until the next one).
/// <see cref="EndsOn"/> is the last day of its last week, or the day before the next period starts if that is sooner.
/// <see cref="Id"/> is 0 for a period not saved yet.
/// </summary>
public sealed record RoutinePeriod(long Id, string Name, DateOnly StartsOn, int Weeks, DateOnly EndsOn)
{
    public bool Contains(DateOnly day) => day >= StartsOn && day <= EndsOn;
}

/// <summary>Routine periods and the routines saved for each, in training.db.</summary>
public interface IRoutineStore
{
    /// <summary>Every period, oldest first, with its end worked out.</summary>
    IReadOnlyList<RoutinePeriod> Periods();

    /// <summary>
    /// Adds the period (<see cref="RoutinePeriod.Id"/> 0) or changes it; <see cref="RoutinePeriod.EndsOn"/> is ignored.
    /// Throws <see cref="InvalidOperationException"/> with a message for her when another period starts the same day.
    /// </summary>
    void Save(RoutinePeriod period);

    /// <summary>The routines saved for the period, in the order she set (Hevy's API doesn't give its folder order).</summary>
    IReadOnlyList<HevyRoutine> Routines(long periodId);

    /// <summary>
    /// Replaces the period's routines with <paramref name="routines"/>, all or nothing. Routines already there keep their place;
    /// new ones go last, in the order given.
    /// </summary>
    void SaveRoutines(long periodId, IReadOnlyList<HevyRoutine> routines);

    /// <summary>Swaps the routine with its neighbour: <paramref name="offset"/> -1 moves it up, 1 down. Nothing happens at either end.</summary>
    void MoveRoutine(long periodId, string routineId, int offset);

    /// <summary>The routine her latest synced workout was started from, or null when none was.</summary>
    string? LastRoutineId();

    /// <summary>Synced workouts from <paramref name="from"/> to <paramref name="to"/> (her local days), counted by the routine they were started from; "" for none.</summary>
    IReadOnlyDictionary<string, int> SessionsByRoutine(DateOnly from, DateOnly to);
}
