using System.Windows;
using System.Windows.Controls;

namespace WeLoveTraining.Views.Pages;

public partial class CheckInView : UserControl
{
    public CheckInView()
    {
        InitializeComponent();
    }

    // The week opens in the form at the top of the page; scroll there so she sees it.
    private void OnOpenWeekClick(object sender, RoutedEventArgs e) => PageScroll.ScrollToTop();
}
