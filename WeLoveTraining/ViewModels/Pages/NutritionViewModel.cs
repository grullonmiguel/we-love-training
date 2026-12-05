namespace WeLoveTraining.ViewModels.Pages;

public sealed class NutritionViewModel : PageViewModelBase
{
    public override string Title => "Nutrition";

    // Fresh on every visit so the charts show the latest imported days.
    public override bool KeepAlive => false;
}
