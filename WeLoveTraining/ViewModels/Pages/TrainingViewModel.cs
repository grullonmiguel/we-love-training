namespace WeLoveTraining.ViewModels.Pages;

public sealed class TrainingViewModel : PageViewModelBase
{
    public override string Title => "Training";

    // Fresh on every visit so the charts show the latest synced workouts.
    public override bool KeepAlive => false;
}
