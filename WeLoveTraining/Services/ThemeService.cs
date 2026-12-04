using MaterialDesignThemes.Wpf;
using Microsoft.Extensions.Logging;
using System.Windows;
using System.Windows.Media;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services
{
    public sealed class ThemeService : IThemeService
    {
        private readonly PaletteHelper _paletteHelper = new();
        private readonly ISettingsService _settings;
        private readonly ILogger<ThemeService> _logger;
        private PaletteEntry _current;

        public ThemeService(ISettingsService settings, ILogger<ThemeService> logger)
        {
            _settings = settings;
            _logger = logger;
            _current = FindEntry(settings.Current.PrimaryColor);
        }

        public Color PrimaryColor => ParseColor(_current.Primary);

        public void Initialize() => Apply(_current);

        public void SetPalette(PaletteEntry entry)
        {
            Apply(entry);
            _settings.Current.PrimaryColor = entry.Primary;
            _settings.Save();
            _logger.LogInformation("Theme changed to {Name} ({Primary})", entry.Name, entry.Primary);
        }

        private void Apply(PaletteEntry entry)
        {
            _current = entry;

            // Material Design derives the light/dark shades and the readable foreground from this one color.
            var theme = _paletteHelper.GetTheme();
            var primary = ParseColor(entry.Primary);
            theme.SetPrimaryColor(primary);
            theme.SetSecondaryColor(primary);
            _paletteHelper.SetTheme(theme);

            // Replace the fallback brushes from Brushes.xaml. Values set on the application's own
            // dictionary win over merged dictionaries, and DynamicResource users update immediately.
            var resources = Application.Current.Resources;
            resources["AppBackgroundBrush"] = CreateFrozenBrush(entry.Background);
            resources["AppSecondaryBrush"] = CreateFrozenBrush(entry.SecondaryEmphasis);
        }

        /// <summary>Finds the palette entry whose primary matches the saved color, or the default entry.</summary>
        private static PaletteEntry FindEntry(string? savedHex)
        {
            var saved = TryParseColor(savedHex);
            return AppDefaults.Palette.FirstOrDefault(e => ParseColor(e.Primary) == saved)
                   ?? AppDefaults.Palette.FirstOrDefault(e => ParseColor(e.Primary) == ParseColor(AppDefaults.PrimaryColorHex))
                   ?? AppDefaults.Palette[0];
        }

        private static SolidColorBrush CreateFrozenBrush(string hex)
        {
            var brush = new SolidColorBrush(ParseColor(hex));
            brush.Freeze();
            return brush;
        }

        private static Color ParseColor(string hex) => (Color)ColorConverter.ConvertFromString(hex);

        private static Color? TryParseColor(string? hex)
        {
            if (string.IsNullOrWhiteSpace(hex))
            {
                return null;
            }

            try
            {
                return ParseColor(hex);
            }
            catch (FormatException)
            {
                return null;
            }
        }
    }
}
