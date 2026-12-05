using System.Windows;
using System.Windows.Automation;
using WeLoveTraining.ViewModels.Shell;

namespace WeLoveTraining.Views.Shell;

public partial class ShellWindow : Window
{
    public ShellWindow(ShellViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    // Caption button handlers are pure window behavior, so they live in the view rather than the view-model.
    private void OnMinimizeClick(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            SystemCommands.RestoreWindow(this);
        }
        else
        {
            SystemCommands.MaximizeWindow(this);
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);

    // Screen readers land on the PopupBox's inner toggle button, not the PopupBox, so it needs the name too.
    private void OnMoreMenuLoaded(object sender, RoutedEventArgs e)
    {
        if (MoreMenu.Template.FindName("PART_Toggle", MoreMenu) is UIElement toggle)
        {
            AutomationProperties.SetName(toggle, AutomationProperties.GetName(MoreMenu));
        }
    }
}
