using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using System.ComponentModel;
using System.Windows.Data;
using WeLoveTraining.Services.Interfaces;
using WeLoveTraining.ViewModels.Controls;

namespace WeLoveTraining.ViewModels.Pages
{
    /// <summary>
    /// Demonstrates a keep-alive page (counter and note survive navigation), every dialog/snackbar call, the three kinds of
    /// <see cref="WeLoveTraining.Controls.FlyoutPanel"/> (right, left, floating bar) and the <see cref="WeLoveTraining.Controls.SidePane"/>.
    /// Delete this page when you start building real screens.
    /// </summary>
    public sealed partial class PlaygroundViewModel : PageViewModelBase
    {
        private readonly IDialogService _dialogs;
        private readonly ISnackbarService _snackbar;
        private readonly ILogger<PlaygroundViewModel> _logger;

        public PlaygroundViewModel(IDialogService dialogs, ISnackbarService snackbar, ILogger<PlaygroundViewModel> logger)
        {
            _dialogs = dialogs;
            _snackbar = snackbar;
            _logger = logger;
            Items.Filter = KeepItem;
        }

        public override string Title => "Playground";

        // ---------------------------------------------------------------- Panels: each one's open / expanded state (FlyoutViewModel)

        /// <summary>Slides in from the right edge (details, settings, a form).</summary>
        public FlyoutViewModel RightFlyout { get; } = new() { Title = "Right flyout", Subtitle = "Slides in from the right edge" };

        /// <summary>Slides in from the left edge.</summary>
        public FlyoutViewModel LeftFlyout { get; } = new() { Title = "Left flyout", Subtitle = "Slides in from the left edge" };

        /// <summary>A floating toolbar centered at the top (FlyoutBarStyle); its tab parks it at the right edge.</summary>
        public FlyoutViewModel FloatingBar { get; } = new();

        /// <summary>A pane docked on the left of the page that collapses to a rail (a list, filters, navigation).</summary>
        public FlyoutViewModel SidePane { get; } = new() { Title = "Side pane", Subtitle = "Docked; collapses to a rail" };

        // ---------------------------------------------------------------- Side pane demo: chips, a hidden search box, a card list

        private static readonly string[] SampleNames =
            ["Aspen", "Birch", "Cedar", "Cypress", "Elm", "Fir", "Hemlock", "Juniper", "Larch", "Maple", "Oak", "Pine", "Redwood", "Spruce", "Willow"];

        /// <summary>The chips: one per group. Only the first row shows until the chevron opens the rest.</summary>
        public IReadOnlyList<string> Groups { get; } = ["All", "Conifers", "Broadleaf", "Tall", "Small", "Evergreen", "Deciduous", "Coastal", "Mountain", "Wetland", "Urban"];

        /// <summary>The picked chip; it filters the list (the demo assigns groups by name, any rule works).</summary>
        [ObservableProperty]
        private string selectedGroup = "All";

        /// <summary>The search box under the pane header, opened with the magnifying glass.</summary>
        [ObservableProperty]
        private bool isSearchOpen;

        /// <summary>Search text: keeps the list items that contain it.</summary>
        [ObservableProperty]
        private string searchText = string.Empty;

        /// <summary>The list in the pane, filtered by <see cref="SelectedGroup"/> and <see cref="SearchText"/>.</summary>
        public ICollectionView Items { get; } = CollectionViewSource.GetDefaultView(SampleNames.ToList());

        /// <summary>"8 of 15 shown", under the pane title.</summary>
        public string ItemsSummary => $"{Items.Cast<object>().Count()} of {SampleNames.Length} shown";

        /// <summary>The magnifying glass: opens the search box, or closes it and clears the search (a hidden filter would only confuse).</summary>
        [RelayCommand]
        private void ToggleSearch()
        {
            IsSearchOpen = !IsSearchOpen;
            if (!IsSearchOpen)
            {
                SearchText = string.Empty;
            }
        }

        partial void OnSearchTextChanged(string value) => RefreshItems();

        partial void OnSelectedGroupChanged(string value) => RefreshItems();

        private void RefreshItems()
        {
            Items.Refresh();
            OnPropertyChanged(nameof(ItemsSummary));
        }

        private bool KeepItem(object item) =>
            item is string name
            && name.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
            && (SelectedGroup == "All" || Array.IndexOf(Groups.ToArray(), SelectedGroup) % 2 == name.Length % 2);

        [ObservableProperty]
        private int counter;

        [ObservableProperty]
        private string note = string.Empty;

        [ObservableProperty]
        private string lastResult = "(nothing yet)";

        [RelayCommand]
        private void Increment() => Counter++;

        [RelayCommand]
        private async Task ConfirmAsync()
        {
            var confirmed = await _dialogs.ConfirmAsync("Reset counter?", "The counter will go back to zero.", "Reset", "Keep");
            LastResult = $"Confirm dialog returned: {confirmed}";
            if (confirmed)
            {
                Counter = 0;
            }
        }

        [RelayCommand]
        private async Task PromptAsync()
        {
            var text = await _dialogs.PromptAsync("Your name", "Type a name and press OK.", Note);
            LastResult = text is null ? "Prompt dialog was cancelled" : $"Prompt dialog returned: \"{text}\"";
            if (text is not null)
            {
                Note = text;
            }
        }

        [RelayCommand]
        private async Task ShowMessageAsync()
        {
            await _dialogs.ShowMessageAsync("Heads up", "This is a simple message dialog.");
            LastResult = "Message dialog closed";
        }

        [RelayCommand]
        private void ShowSnackbar()
        {
            _logger.LogInformation("Snackbar requested; counter is {Counter}", Counter);
            _snackbar.Show($"Counter is {Counter}", "UNDO", () => Counter = 0);
        }
    }
}
