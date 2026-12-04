using MaterialDesignThemes.Wpf;
using WeLoveTraining.Helpers;
using WeLoveTraining.Services.Interfaces;
using WeLoveTraining.ViewModels.Dialogs;

namespace WeLoveTraining.Services
{
    /// <summary>
    /// Shows dialogs through Material Design's DialogHost (the one named <see cref="AppDefaults.RootDialogIdentifier"/>).
    /// The view for each dialog view-model comes from the DataTemplates in Views/ViewTemplates.xaml.
    /// </summary>
    public sealed class DialogService : IDialogService
    {
        // DialogHost allows a single open dialog, so queue concurrent requests.
        private readonly SemaphoreSlim _gate = new(1, 1);

        public async Task<TResult?> ShowAsync<TResult>(DialogViewModelBase<TResult> viewModel)
        {
            await _gate.WaitAsync();
            try
            {
                ((IDialogViewModel)viewModel).AttachClose(result => DialogHost.Close(AppDefaults.RootDialogIdentifier, result));

                var result = await DialogHost.Show(viewModel, AppDefaults.RootDialogIdentifier);
                return result is TResult typed ? typed : default;
            }
            finally
            {
                _gate.Release();
            }
        }

        public Task<bool> ConfirmAsync(string title, string message, string confirmText = "OK", string cancelText = "Cancel") =>
            ShowAsync(new ConfirmDialogViewModel(title, message, confirmText, cancelText, showCancel: true));

        public Task ShowMessageAsync(string title, string message, string closeText = "OK") =>
            ShowAsync(new ConfirmDialogViewModel(title, message, closeText, string.Empty, showCancel: false));

        public Task<string?> PromptAsync(string title, string message, string? initialValue = null, string confirmText = "OK", string cancelText = "Cancel") =>
            ShowAsync(new PromptDialogViewModel(title, message, initialValue, confirmText, cancelText));
    }
}
