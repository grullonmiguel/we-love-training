using WeLoveTraining.Helpers;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services;

public sealed class HevySync(IHevyClient hevy, IHevyStore store, IRoutineStore routines, IImportService imports) : IHevySync
{
    // Changes are asked for from a little before the last sync started, so a gap between this PC's clock and Hevy's
    // loses nothing; re-saving a workout is harmless.
    private static readonly TimeSpan ClockMargin = TimeSpan.FromMinutes(5);

    public async Task<HevySyncResult> SyncAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var startedAt = DateTimeOffset.UtcNow;
        var last = store.LastSync();
        var saved = 0;
        var deleted = 0;

        // Every time (a few pages): new exercises can come from a workout or a routine, and their details can change.
        await ReadAllAsync("exercises", page => hevy.GetExerciseTemplatesAsync(page, cancellationToken), store.SaveExerciseTemplates, progress);

        if (last is null)
        {
            await ReadAllAsync("workouts", page => hevy.GetWorkoutsAsync(page, cancellationToken), workouts =>
            {
                store.SaveWorkouts(workouts);
                saved += workouts.Count;
            }, progress);
        }
        else
        {
            await ReadAllAsync("changes", page => hevy.GetWorkoutEventsAsync(last.Value - ClockMargin, page, cancellationToken), events =>
            {
                // In Hevy's order, so a workout changed and then deleted ends up deleted.
                foreach (var change in events)
                {
                    if (change.Workout is { } workout)
                    {
                        store.SaveWorkouts([workout]);
                        saved++;
                    }
                    else if (change.Type == "deleted" && change.Id is { } id)
                    {
                        store.DeleteWorkout(id);
                        deleted++;
                    }
                }
            }, progress);
        }

        // Routines are copied into the period running today, or between periods into the next one, so they show before its
        // first day. A period that has ended keeps the routines it had.
        if (RoutinePeriods.ForRoutines(routines.Periods(), DateOnly.FromDateTime(DateTime.Today)) is { } period)
        {
            var current = new List<HevyRoutine>();
            await ReadAllAsync("routines", page => hevy.GetRoutinesAsync(page, cancellationToken), current.AddRange, progress);
            routines.SaveRoutines(period.Id, current);
        }

        store.SetLastSync(startedAt);
        return new HevySyncResult(saved, deleted);
    }

    // Every page, each kept unchanged in imports\ before its rows are saved.
    private async Task ReadAllAsync<T>(string what, Func<int, Task<HevyPage<T>>> read, Action<IReadOnlyList<T>> save, IProgress<string>? progress)
    {
        for (var page = 1; ; page++)
        {
            var result = await read(page);
            progress?.Report($"Reading {what} from Hevy, page {page} of {Math.Max(1, result.PageCount)}…");
            imports.SaveDownload("hevy", $"{what}-page-{page}.json", result.Json);
            save(result.Items);
            if (page >= result.PageCount)
            {
                return;
            }
        }
    }
}
