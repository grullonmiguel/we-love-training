using Microsoft.Extensions.DependencyInjection;
using WeLoveTraining.Services;
using WeLoveTraining.Services.Interfaces;
using WeLoveTraining.ViewModels.Pages;
using WeLoveTraining.ViewModels.Shell;
using WeLoveTraining.Views.Shell;

namespace WeLoveTraining.Extensions;

/// <summary>All DI registrations for the app, in one place.</summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        // Services (one instance for the whole app).
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<ISnackbarService, SnackbarService>();
        services.AddSingleton<IEventLogService, EventLogService>();
        services.AddSingleton<IFilePickerService, FilePickerService>();

        // Storage: training.db in the data folder. Pages use the stores, never the database directly.
        services.AddSingleton<IDatabase, Database>();
        services.AddSingleton<IMeasurementStore, MeasurementStore>();
        services.AddSingleton<ITargetStore, TargetStore>();
        services.AddSingleton<IBodyFatStore, BodyFatStore>();
        services.AddSingleton<IImportService, ImportService>();

        services.AddSingleton<IHevyClient, HevyClient>();
        services.AddSingleton<IHevyStore, HevyStore>();
        services.AddSingleton<IHevySync, HevySync>();
        services.AddSingleton<IRoutineStore, RoutineStore>();

        // Training from Hevy sync; nutrition is sample data until the Cronometer parser exists (swap that line then).
        services.AddSingleton<ITrainingLog, HevyTrainingLog>();
        services.AddSingleton<INutritionLog, SampleNutritionLog>();

        // Shell.
        services.AddSingleton<ShellViewModel>();
        services.AddSingleton<ShellWindow>();

        // Pages are transient: NavigationService decides which instances to keep alive.
        // Register new pages here and map them to a view in Views/ViewTemplates.xaml.
        services.AddTransient<HomeViewModel>();
        services.AddTransient<LogViewModel>();
        services.AddTransient<TrainingViewModel>();
        services.AddTransient<NutritionViewModel>();
        services.AddTransient<CoachViewModel>();
        services.AddTransient<ProfileViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<AboutViewModel>();

        return services;
    }
}
