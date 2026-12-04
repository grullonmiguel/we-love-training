namespace WeLoveTraining.Models
{
    /// <summary>User settings persisted to %LocalAppData%\&lt;AppName&gt;\settings.json.</summary>
    public sealed class AppSettings
    {
        /// <summary>Primary color as a hex string, or null to use <see cref="Helpers.AppDefaults.PrimaryColorHex"/>.</summary>
        public string? PrimaryColor { get; set; }
    }
}
