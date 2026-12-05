using System.Reflection;
using System.Runtime.InteropServices;
using WeLoveTraining.Helpers;

namespace WeLoveTraining.ViewModels.Pages;

public sealed class AboutViewModel : PageViewModelBase
{
    public override string Title => "About";

    public override bool KeepAlive => false;

    public string AppName => AppDefaults.AppName;

    public string Version { get; } = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "unknown";

    public string Runtime { get; } = RuntimeInformation.FrameworkDescription;
}
