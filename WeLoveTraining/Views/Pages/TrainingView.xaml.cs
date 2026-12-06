using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Data;

namespace WeLoveTraining.Views.Pages;

public partial class TrainingView : UserControl
{
    public TrainingView()
    {
        InitializeComponent();
    }

    // WPF doesn't announce a LiveSetting element by itself: raise the event so screen readers read the new text.
    private void OnLiveTextUpdated(object? sender, DataTransferEventArgs e) =>
        UIElementAutomationPeer.CreatePeerForElement((UIElement)sender!)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
}
