namespace WeLoveTraining.Services.Interfaces;

/// <summary>One logged value: which <see cref="Models.Metric"/>, on which day, as text (numbers in invariant culture).</summary>
public sealed record Measurement(string Key, DateOnly Day, string Value);

/// <summary>What she logs, each value on its own. There is at most one per metric per day.</summary>
public interface IMeasurementStore
{
    /// <summary>Everything logged from <paramref name="from"/> to <paramref name="to"/> inclusive, oldest first.</summary>
    IReadOnlyList<Measurement> List(DateOnly from, DateOnly to);

    /// <summary>One metric's value on every day that has one, oldest first.</summary>
    IReadOnlyList<(DateOnly Day, string Value)> History(string key);

    /// <summary>Saves the day's value, replacing an earlier one. An empty value removes it.</summary>
    void Save(string key, DateOnly day, string? value);
}
