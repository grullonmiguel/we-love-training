using WeLoveTraining.Helpers;

namespace WeLoveTraining.Services.Interfaces;

/// <summary>The daily targets she sets in Settings. Each kind is a constant here.</summary>
public static class TargetKind
{
    public const string Calories = "calories";
    public const string Protein = "protein";
}

/// <summary>Daily targets with the day each one started, so past days keep the target they had (<see cref="DatedTargets"/>).</summary>
public interface ITargetStore
{
    /// <summary>Every change of that target, oldest first.</summary>
    IReadOnlyList<DatedTarget> History(string kind);

    /// <summary>Sets the target from <paramref name="startsOn"/> on (null: no target). A second change the same day replaces the first.</summary>
    void Set(string kind, int? value, DateOnly startsOn);
}
