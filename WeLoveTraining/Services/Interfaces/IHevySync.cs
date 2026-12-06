namespace WeLoveTraining.Services.Interfaces;

/// <summary>What a sync changed: workouts added or updated, and workouts removed because she deleted them in Hevy.</summary>
public sealed record HevySyncResult(int Saved, int Deleted);

/// <summary>Brings her Hevy workouts, exercise list and the current routine period's routines into training.db.</summary>
public interface IHevySync
{
    /// <summary>
    /// The first sync reads everything; later ones only what changed since the last. Reports each page to
    /// <paramref name="progress"/>. A failure throws (<see cref="HevyException"/> from Hevy) and keeps what was saved;
    /// the next sync covers the rest.
    /// </summary>
    Task<HevySyncResult> SyncAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default);
}
