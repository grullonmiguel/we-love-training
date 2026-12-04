using WeLoveTraining.ViewModels.Dialogs;

namespace WeLoveTraining.Services.Interfaces
{
    /// <summary>
    /// Shows modal dialogs on top of the window and returns what the user chose to the caller.
    /// Only one dialog is shown at a time; extra requests wait their turn.
    /// </summary>
    public interface IDialogService
    {
        /// <summary>Shows any dialog view-model and returns its result (default if dismissed).</summary>
        Task<TResult?> ShowAsync<TResult>(DialogViewModelBase<TResult> viewModel);

        /// <summary>OK / Cancel question. Returns true when confirmed.</summary>
        Task<bool> ConfirmAsync(string title, string message, string confirmText = "OK", string cancelText = "Cancel");

        /// <summary>Single "OK" notice.</summary>
        Task ShowMessageAsync(string title, string message, string closeText = "OK");

        /// <summary>Asks for a line of text. Returns null if cancelled.</summary>
        Task<string?> PromptAsync(string title, string message, string? initialValue = null, string confirmText = "OK", string cancelText = "Cancel");
    }
}
