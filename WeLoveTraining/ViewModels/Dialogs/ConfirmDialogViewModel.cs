using CommunityToolkit.Mvvm.Input;

namespace WeLoveTraining.ViewModels.Dialogs
{
    /// <summary>Message with a confirm button and an optional cancel button. Returns true when confirmed.</summary>
    public sealed partial class ConfirmDialogViewModel : DialogViewModelBase<bool>
    {
        public ConfirmDialogViewModel(string title, string message, string confirmText, string cancelText, bool showCancel)
        {
            Title = title;
            Message = message;
            ConfirmText = confirmText;
            CancelText = cancelText;
            ShowCancel = showCancel;
        }

        public override string Title { get; }

        public string Message { get; }

        public string ConfirmText { get; }

        public string CancelText { get; }

        public bool ShowCancel { get; }

        [RelayCommand]
        private void Confirm() => Close(true);
    }
}
