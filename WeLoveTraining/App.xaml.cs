using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NLog;
using NLog.Extensions.Logging;
using System.Windows;
using System.Windows.Threading;
using WeLoveTraining.Extensions;
using WeLoveTraining.Services.Interfaces;
using WeLoveTraining.Views.Shell;

namespace WeLoveTraining
{
    public partial class App : Application
    {
        private static readonly NLog.Logger Log = LogManager.GetCurrentClassLogger();

        private IHost? _host;

        public App()
        {
            // Last-chance handlers: log everything that would otherwise crash silently.
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                Log.Fatal(e.ExceptionObject as Exception, "Unhandled exception (terminating: {Terminating})", e.IsTerminating);
            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                Log.Error(e.Exception, "Unobserved task exception");
                e.SetObserved();
            };
        }

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var builder = Host.CreateApplicationBuilder(e.Args);
            builder.Logging.ClearProviders();
            builder.Logging.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Trace); // NLog.config decides what is written.
            builder.Logging.AddNLog();
            builder.Services.AddAppServices();

            _host = builder.Build();
            await _host.StartAsync();

            // Apply the brand color before the first window shows, so there is no color flash.
            _host.Services.GetRequiredService<IThemeService>().Initialize();

            var shell = _host.Services.GetRequiredService<ShellWindow>();
            MainWindow = shell;
            shell.Show();

            Log.Info("Application started");
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            Log.Info("Application exiting");

            if (_host is not null)
            {
                _host.Services.GetRequiredService<ISettingsService>().Save();
                await _host.StopAsync();
                _host.Dispose();
            }

            LogManager.Shutdown();
            base.OnExit(e);
        }

        private async void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Log.Error(e.Exception, "Unhandled UI exception");
            e.Handled = true;

            try
            {
                if (_host?.Services.GetService<IDialogService>() is { } dialogs && MainWindow is { IsLoaded: true })
                {
                    await dialogs.ShowMessageAsync("Something went wrong", e.Exception.Message);
                    return;
                }
            }
            catch (Exception dialogException)
            {
                Log.Error(dialogException, "Could not show the error dialog");
            }

            MessageBox.Show(e.Exception.Message, "Something went wrong", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
