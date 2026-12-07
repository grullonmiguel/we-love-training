using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MaterialDesignThemes.Wpf;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;
using WeLoveTraining.ViewModels.Pages;

namespace WeLoveTraining.ViewModels.Shell;

/// <summary>Drives the main window: sidebar, current page, and the settings menu in the top bar.</summary>
public sealed partial class ShellViewModel : ObservableObject
{
    private readonly INavigationService _navigation;

    public ShellViewModel(INavigationService navigation, ISnackbarService snackbar)
    {
        _navigation = navigation;
        SnackbarMessageQueue = snackbar.MessageQueue;

        // Add your pages here (and a DataTemplate in Views/ViewTemplates.xaml). Settings and About are in the top bar's menu.
        NavigationItems =
        [
            new NavigationItem("Home", PackIconKind.HomeOutline, typeof(HomeViewModel)),
            new NavigationItem("Log", PackIconKind.NotebookEditOutline, typeof(LogViewModel)),
            new NavigationItem("Training", PackIconKind.Dumbbell, typeof(TrainingViewModel)),
            new NavigationItem("Nutrition", PackIconKind.FoodAppleOutline, typeof(NutritionViewModel)),
            new NavigationItem("Coach", PackIconKind.WhistleOutline, typeof(CoachViewModel)),
            new NavigationItem("Profile", PackIconKind.AccountOutline, typeof(ProfileViewModel)),
        ];

        _navigation.CurrentPageChanged += OnCurrentPageChanged;
        SelectedNavigationItem = NavigationItems[0];
    }

    public string AppName => AppDefaults.AppName;

    public IReadOnlyList<NavigationItem> NavigationItems { get; }

    public ISnackbarMessageQueue SnackbarMessageQueue { get; }

    /// <summary>The sidebar always starts collapsed (a narrow icon rail); the toggle in the sidebar expands it for the session. It is not saved.</summary>
    [ObservableProperty]
    private bool isSidebarExpanded;

    [ObservableProperty]
    private NavigationItem? selectedNavigationItem;

    [ObservableProperty]
    private IPageViewModel? currentPage;

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    // Settings and About are not in the sidebar; they open from the "Settings" (three dots) menu in the top bar.
    // While one of them is shown, no sidebar item is selected (see OnCurrentPageChanged).
    [RelayCommand]
    private void OpenSettings() => _navigation.NavigateTo<SettingsViewModel>();

    [RelayCommand]
    private void OpenAbout() => _navigation.NavigateTo<AboutViewModel>();

    partial void OnSelectedNavigationItemChanged(NavigationItem? value)
    {
        if (value is not null)
        {
            _navigation.NavigateTo(value.PageType);
        }
    }

    private void OnCurrentPageChanged(object? sender, EventArgs e)
    {
        CurrentPage = _navigation.CurrentPage;

        // Keep the highlighted sidebar item in sync when code navigates (not only when the user clicks).
        var type = CurrentPage?.GetType();
        SelectedNavigationItem = NavigationItems.FirstOrDefault(item => item.PageType == type);
    }
}
