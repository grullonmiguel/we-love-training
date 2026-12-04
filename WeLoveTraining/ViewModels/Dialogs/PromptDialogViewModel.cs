using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WeLoveTraining.ViewModels.Dialogs
{
    /// <summary>Asks for a line of text. Returns the text, or null when cancelled.</summary>
    public sealed partial class PromptDialogViewModel : DialogViewModelBase<string?>
    {
        public PromptDialogViewModel(string title, string message, string? initialValue, string confirmText, string cancelText)
        {
            Title = title;
            Message = message;
            InputValue = initialValue ?? string.Empty;
            ConfirmText = confirmText;
            CancelText = cancelText;
        }

        public override string Title { get; }

        public string Message { get; }

        public string ConfirmText { get; }

        public string CancelText { get; }

        [ObservableProperty]
        private string inputValue;

        [RelayCommand]
        private void Confirm() => Close(InputValue);
    }
}
