using System.Reflection;
using System.Runtime.InteropServices;

namespace WeLoveTraining.ViewModels.Pages
{
    /// <summary>Example of a page that does NOT keep alive: a new instance is created on every visit.</summary>
    public sealed class AboutViewModel : PageViewModelBase
    {
        public override string Title => "About";

        public override bool KeepAlive => false;

        public DateTime CreatedAt { get; } = DateTime.Now;

        public string InstanceId { get; } = Guid.NewGuid().ToString("N")[..8];

        public string Version { get; } = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";

        public string Runtime { get; } = RuntimeInformation.FrameworkDescription;
    }
}
