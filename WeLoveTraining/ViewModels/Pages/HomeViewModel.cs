namespace WeLoveTraining.ViewModels.Pages;

public sealed class HomeViewModel : PageViewModelBase
{
    public override string Title => "Home";

    // Fresh on every visit so the week's numbers include the latest check-in, sync and import.
    public override bool KeepAlive => false;
}
