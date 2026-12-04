using System.IO;
using WeLoveTraining.Models;

namespace WeLoveTraining.Helpers
{
    /// <summary>
    /// App-wide constants. Change the name and brand color here when you start a new project from the template.
    /// </summary>
    public static class AppDefaults
    {
        /// <summary>Shown in the brand block, the window title and used for the settings/log folder name.</summary>
        public const string AppName = "We Love Training";

        /// <summary>
        /// Default primary (brand) color. Any hex color works. At runtime the Settings page can change it,
        /// and the choice is saved to the user's settings file.
        /// </summary>
        public const string PrimaryColorHex = "#430099";

        /// <summary>
        /// Selectable themes shown on the Themes page: primary color, page background, and the sidebar / top bar shade. The first entry
        /// is the default and must match <see cref="PrimaryColorHex"/>.
        /// </summary>
        public static readonly IReadOnlyList<PaletteEntry> Palette = new[]
        {
            new PaletteEntry("Rose", "#A6143D", "#FCEDF4", "#FFEBF1"),
            new PaletteEntry("Purple", "#430099", "#EDEBF2", "#E3E1ED"),
            new PaletteEntry("Teal", "#00796B", "#EAF3F1", "#DDECE9"),
            new PaletteEntry("Blue", "#2D5184", "#EAF0F8", "#DEE7F4"),
            new PaletteEntry("Slate", "#2C3444", "#EFF0F3", "#E3E6EB"),
            new PaletteEntry("Green", "#2E7D32", "#EEF4ED", "#E4EEE3"),
            new PaletteEntry("Crimson", "#B71C1C", "#F7EEEE", "#F2E2E2"),
        };

        /// <summary>Identifier of the DialogHost in ShellWindow. IDialogService shows every dialog on it.</summary>
        public const string RootDialogIdentifier = "RootDialog";

        /// <summary>Folder under %LocalAppData% for settings and logs.</summary>
        public static string DataFolder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName);
    }
}
