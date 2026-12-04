using Microsoft.Extensions.Logging;
using System.IO;
using System.Text.Json;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services
{
    public sealed class SettingsService : ISettingsService
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        private readonly ILogger<SettingsService> _logger;
        private readonly string _filePath = Path.Combine(AppDefaults.DataFolder, "settings.json");

        public SettingsService(ILogger<SettingsService> logger)
        {
            _logger = logger;
            Current = Load();
        }

        public AppSettings Current { get; }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(AppDefaults.DataFolder);
                File.WriteAllText(_filePath, JsonSerializer.Serialize(Current, JsonOptions));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not save settings to {Path}", _filePath);
            }
        }

        private AppSettings Load()
        {
            try
            {
                if (File.Exists(_filePath))
                {
                    return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_filePath)) ?? new AppSettings();
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not read settings from {Path}; using defaults", _filePath);
            }

            return new AppSettings();
        }
    }
}
