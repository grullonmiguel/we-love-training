namespace WeLoveTraining.Services.Interfaces;

/// <summary>
/// The stretch of time a set of routines is followed: a name, the first day, and one week type per week ("Carga, CHOQUE").
/// <see cref="EndsOn"/> is the last day of its last week, or the day before the next period starts if that is sooner.
/// <see cref="Id"/> is 0 for a period not saved yet.
/// </summary>
public sealed record RoutinePeriod(long Id, string Name, DateOnly StartsOn, string WeekTypes, DateOnly EndsOn)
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

    /// <summary>The routines saved for the period, in Hevy's order.</summary>
    IReadOnlyList<HevyRoutine> Routines(long periodId);

    /// <summary>Replaces the period's routines with <paramref name="routines"/>, all or nothing.</summary>
    void SaveRoutines(long periodId, IReadOnlyList<HevyRoutine> routines);

    /// <summary>Synced workouts from <paramref name="from"/> to <paramref name="to"/> (her local days), counted by the routine they were started from; "" for none.</summary>
    IReadOnlyDictionary<string, int> SessionsByRoutine(DateOnly from, DateOnly to);
}
