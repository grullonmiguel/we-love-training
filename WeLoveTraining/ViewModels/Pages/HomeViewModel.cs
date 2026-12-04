using WeLoveTraining.Helpers;

namespace WeLoveTraining.ViewModels.Pages
{
    public sealed class HomeViewModel : PageViewModelBase
    {
        public override string Title => "Home";

        public string AppName => AppDefaults.AppName;
    }
}
