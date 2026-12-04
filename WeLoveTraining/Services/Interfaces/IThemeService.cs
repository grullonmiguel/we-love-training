using System.Windows.Media;
using WeLoveTraining.Models;

namespace WeLoveTraining.Services.Interfaces
{
    /// <summary>
    /// Changes the app's theme at runtime: the brand color through Material Design's palette, plus the
    /// AppBackgroundBrush and AppSecondaryBrush resources.
    /// </summary>
    public interface IThemeService
    {
        /// <summary>The primary color of the active palette entry.</summary>
        Color PrimaryColor { get; }

        /// <summary>Applies the saved palette entry (or the default). Call once at startup, before the first window shows.</summary>
        void Initialize();

        /// <summary>Applies a palette entry (primary, background, secondary) everywhere immediately and saves the choice.</summary>
        void SetPalette(PaletteEntry entry);
    }
}
