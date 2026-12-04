using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WeLoveTraining.ViewModels.Controls
{
    /// <summary>
    /// State for a <see cref="WeLoveTraining.Controls.FlyoutPanel"/>: title, open/closed and expanded/minimized.
    /// Use it as is, or inherit from it to carry the flyout's own data (results, details, a form, ...).
    /// <code>
    /// &lt;controls:FlyoutPanel Title="{Binding Details.Title}" Subtitle="{Binding Details.Subtitle}"
    ///                       IsOpen="{Binding Details.IsOpen}" IsExpanded="{Binding Details.IsExpanded}"&gt;
    /// </code>
    /// </summary>
    public partial class FlyoutViewModel : ObservableObject
    {
        [ObservableProperty]
        private string title = string.Empty;

        [ObservableProperty]
        private string? subtitle;

        /// <summary>Whether the flyout is shown at all (expanded or minimized).</summary>
        [ObservableProperty]
        private bool isOpen;

        /// <summary>Whether the flyout is slid in (true) or minimized to its tab (false).</summary>
        [ObservableProperty]
        private bool isExpanded = true;

        /// <summary>Shows the flyout slid in, whether it was closed or minimized.</summary>
        [RelayCommand]
        public void Open()
        {
            IsExpanded = true;
            IsOpen = true;
        }

        /// <summary>Expands or minimizes. Opens the flyout if it is closed.</summary>
        [RelayCommand]
        public void Toggle()
        {
            if (!IsOpen)
            {
                Open();
                return;
            }

            IsExpanded = !IsExpanded;
        }

        /// <summary>Closes the flyout completely (the tab disappears too).</summary>
        [RelayCommand]
        public void Close() => IsOpen = false;
    }
}
