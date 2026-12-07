using System.Text.Json.Serialization;

namespace WeLoveTraining.Models;

/// <summary>User settings persisted to %LocalAppData%\&lt;AppName&gt;\settings.json.</summary>
public sealed class AppSettings
{
    /// <summary>What the Home greeting calls her ("Welcome back, Gigi!"); empty for a plain greeting.</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>Primary color as a hex string, or null to use <see cref="Helpers.AppDefaults.PrimaryColorHex"/>.</summary>
    public string? PrimaryColor { get; set; }

    /// <summary>Older settings files only: the calorie target, moved to the database with its start date (<see cref="Services.TargetStore"/>).</summary>
    [Obsolete("Targets are in the database: use ITargetStore.")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? CalorieTarget { get; set; }

    /// <summary>Older settings files only: the protein target, moved to the database like <see cref="CalorieTarget"/>.</summary>
    [Obsolete("Targets are in the database: use ITargetStore.")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? ProteinTarget { get; set; }

    public int StrengthDaysPerWeek { get; set; } = 3;

    /// <summary>The day her check-in week starts. Check-ins are stored by that day, so changing it starts a new week.</summary>
    public DayOfWeek WeekStartDay { get; set; } = DayOfWeek.Monday;

    /// <summary>Older settings files only: the program's first day, moved to the database as a routine period (<see cref="Services.RoutineStore"/>).</summary>
    [Obsolete("Programs are routine periods in the database: use IRoutineStore.")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateOnly? ProgramStart { get; set; }

    /// <summary>Older settings files only: the program's week types, moved with <see cref="ProgramStart"/>.</summary>
    [Obsolete("Programs are routine periods in the database: use IRoutineStore.")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ProgramWeeks { get; set; }

    /// <summary>Injuries, conditions and exercise limits the AI coach must respect.</summary>
    public string SafetyNotes { get; set; } = string.Empty;

    public AiProvider AiProvider { get; set; } = AiProvider.CopyPaste;

    /// <summary>The AI provider's API key, encrypted for this Windows user (see <see cref="Helpers.Secrets"/>).</summary>
    public string? AiApiKeyProtected { get; set; }

    /// <summary>The Hevy API key, encrypted for this Windows user (see <see cref="Helpers.Secrets"/>).</summary>
    public string? HevyApiKeyProtected { get; set; }
}
