namespace WeLoveTraining.Models;

/// <summary>User settings persisted to %LocalAppData%\&lt;AppName&gt;\settings.json.</summary>
public sealed class AppSettings
{
    /// <summary>Primary color as a hex string, or null to use <see cref="Helpers.AppDefaults.PrimaryColorHex"/>.</summary>
    public string? PrimaryColor { get; set; }

    /// <summary>Daily calorie target, or null when not set yet.</summary>
    public int? CalorieTarget { get; set; }

    /// <summary>Daily protein target in grams, or null when not set yet.</summary>
    public int? ProteinTarget { get; set; }

    public int StrengthDaysPerWeek { get; set; } = 3;

    /// <summary>Injuries, conditions and exercise limits the AI coach must respect.</summary>
    public string SafetyNotes { get; set; } = string.Empty;

    public AiProvider AiProvider { get; set; } = AiProvider.CopyPaste;

    /// <summary>The AI provider's API key, encrypted for this Windows user (see <see cref="Helpers.Secrets"/>).</summary>
    public string? AiApiKeyProtected { get; set; }

    /// <summary>The Hevy API key, encrypted for this Windows user (see <see cref="Helpers.Secrets"/>).</summary>
    public string? HevyApiKeyProtected { get; set; }
}
