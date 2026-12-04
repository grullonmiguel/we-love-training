using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Media;

namespace WeLoveTraining.Models
{
    /// <summary>A selectable theme swatch on the Settings page. The swatch shows the primary color.</summary>
    public sealed partial class ColorOption : ObservableObject
    {
        public ColorOption(PaletteEntry entry)
        {
            Entry = entry;
            Name = entry.Name;
            Color = (Color)ColorConverter.ConvertFromString(entry.Primary);
            Brush = new SolidColorBrush(Color);
            Brush.Freeze();
        }

        /// <summary>The palette entry (primary, background, secondary) this swatch applies.</summary>
        public PaletteEntry Entry { get; }

        public string Name { get; }

        public Color Color { get; }

        public Brush Brush { get; }

        [ObservableProperty]
        private bool isSelected;
    }
}
