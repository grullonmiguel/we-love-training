using CommunityToolkit.Mvvm.Input;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.ViewModels.Pages
{
    public sealed partial class SettingsViewModel : PageViewModelBase
    {
        private readonly IThemeService _theme;

        public SettingsViewModel(IThemeService theme)
        {
            _theme = theme;
            ColorOptions = AppDefaults.Palette.Select(entry => new ColorOption(entry)).ToList();

            foreach (var option in ColorOptions)
            {
                option.IsSelected = option.Color == theme.PrimaryColor;
            }
        }

        public override string Title => "Themes";

        // Starts fresh on every visit: the swatch selection is re-read from the theme service each time.
        public override bool KeepAlive => false;

        public IReadOnlyList<ColorOption> ColorOptions { get; }

        [RelayCommand]
        private void SelectColor(ColorOption option)
        {
            foreach (var other in ColorOptions)
            {
                other.IsSelected = ReferenceEquals(other, option);
            }

            _theme.SetPalette(option.Entry);
        }
    }
}
