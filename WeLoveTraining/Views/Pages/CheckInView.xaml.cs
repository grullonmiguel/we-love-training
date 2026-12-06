using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WeLoveTraining.ViewModels.Pages;

namespace WeLoveTraining.Views.Pages;

public partial class CheckInView : UserControl
{
    public CheckInView()
    {
        InitializeComponent();
    }

    // A card picked in the past check-ins pane opens its week at the top of the form. The list also reselects when the
    // week in the form changes or the list is rebuilt; those already show that week, so nothing opens.
    private void OnHistorySelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems is [PastCheckIn picked]
            && DataContext is CheckInViewModel vm
            && picked.WeekStart != vm.WeekStart
            && vm.OpenWeekCommand.CanExecute(picked.WeekStart))
        {
            vm.OpenWeekCommand.Execute(picked.WeekStart);
            PageScroll.ScrollToTop();
        }
    }

    // The search box takes the cursor as soon as the magnifying glass shows it.
    private void OnHistorySearchVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            Keyboard.Focus((IInputElement)sender);
        }
    }
}
