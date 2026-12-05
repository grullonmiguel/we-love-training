namespace WeLoveTraining.Services.Interfaces;

/// <summary>One body fat measurement: the day, the percentage, and how it was measured (scale, calipers, DEXA), if she noted it.</summary>
public sealed record BodyFatEntry(DateOnly MeasuredOn, double Percent, string? Method);

/// <summary>Body fat measurements, taken any day of the year rather than weekly. At most one per day.</summary>
public interface IBodyFatStore
{
    /// <summary>Every measurement, oldest first.</summary>
    IReadOnlyList<BodyFatEntry> List();

    /// <summary>Adds the measurement, or replaces the one already on that day.</summary>
    void Save(BodyFatEntry entry);

    void Delete(DateOnly measuredOn);
}
