namespace WeLoveTraining.Models
{
    /// <summary>
    /// One selectable theme: the brand (primary) color, the app background and a darker neutral tint for the chrome. All values are hex strings.
    /// </summary>
    public sealed class PaletteEntry
    {
        public PaletteEntry(string name, string primary, string background, string secondaryEmphasis)
        {
            Name = name;
            Primary = primary;
            Background = background;
            SecondaryEmphasis = secondaryEmphasis;
        }

        /// <summary>Display name shown as the swatch tooltip.</summary>
        public string Name { get; }

        /// <summary>Brand color (buttons, selected nav item, logo, accents). Used sparingly, not for large surfaces.</summary>
        public string Primary { get; }

        /// <summary>Main application background color.</summary>
        public string Background { get; }

        /// <summary>Slightly darker than <see cref="Background"/>; the shade of the sidebar and the top bar (AppSecondaryBrush).</summary>
        public string SecondaryEmphasis { get; }
    }
}
