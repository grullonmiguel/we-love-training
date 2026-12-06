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
        var templateIds = new HashSet<string>(); // exercises named by changed workouts

        if (last is null)
        {
            await SyncTemplatesAsync(progress, cancellationToken);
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
                        templateIds.UnionWith(workout.Exercises.Select(e => e.ExerciseTemplateId));
                    }
                    else if (change.Type == "deleted" && change.Id is { } id)
                    {
                        store.DeleteWorkout(id);
                        deleted++;
                    }
                }
            }, progress);

            // A new custom exercise, or one Hevy added since: the charts need its muscle group.
            templateIds.ExceptWith(store.ExerciseTemplates().Select(t => t.Id));
            if (templateIds.Count > 0)
            {
                await SyncTemplatesAsync(progress, cancellationToken);
            }
        }

        // Routines are copied into the period running today; a period that has ended keeps the routines it had.
        if (RoutinePeriods.Current(routines.Periods(), DateOnly.FromDateTime(DateTime.Today)) is { } period)
        {
            var current = new List<HevyRoutine>();
            await ReadAllAsync("routines", page => hevy.GetRoutinesAsync(page, cancellationToken), current.AddRange, progress);
            routines.SaveRoutines(period.Id, current);
        }

        store.SetLastSync(startedAt);
        return new HevySyncResult(saved, deleted);
    }

    private Task SyncTemplatesAsync(IProgress<string>? progress, CancellationToken cancellationToken) =>
        ReadAllAsync("exercises", page => hevy.GetExerciseTemplatesAsync(page, cancellationToken), store.SaveExerciseTemplates, progress);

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
