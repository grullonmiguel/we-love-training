using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WeLoveTraining.ViewModels.Dialogs
{
    /// <summary>
    /// Edits one value: typed in a box, or picked from <see cref="Options"/> when given. A required value cannot be saved empty: Save
    /// shows <see cref="RequiredMessage"/> in the error banner and keeps the dialog open. Returns the trimmed value, or null when cancelled.
    /// </summary>
    public sealed partial class EditValueDialogViewModel : DialogViewModelBase<string?>
    {
        public EditValueDialogViewModel(
            string title,
            string message,
            string label,
            string? initialValue,
            bool isRequired,
            string requiredMessage,
            IReadOnlyList<string>? options = null,
            string? actionLabel = null,
            Func<string, (bool? Ok, string Message)>? action = null,
            bool? actionOk = null)
        {
            Title = title;
            Message = message;
            Label = label;
            IsRequired = isRequired;
            RequiredMessage = requiredMessage;
            Options = options;
            ActionLabel = actionLabel;
            _action = action;
            this.actionOk = actionOk;
            inputValue = initialValue ?? string.Empty;
        }

        public override string Title { get; }

        /// <summary>What the value is for, in a sentence.</summary>
        public string Message { get; }

        /// <summary>The hint over the box or list ("AD User").</summary>
        public string Label { get; }

        public bool IsRequired { get; }

        /// <summary>Why the value cannot be empty, shown in the error banner.</summary>
        public string RequiredMessage { get; }

        /// <summary>When set, the value is picked from this list instead of typed.</summary>
        public IReadOnlyList<string>? Options { get; }

        public bool HasOptions => Options is not null;

        private readonly Func<string, (bool? Ok, string Message)>? _action;

        /// <summary>Text of the optional extra button (e.g. "Test connection"); null hides it.</summary>
        public string? ActionLabel { get; }

        public bool HasAction => _action is not null;

        /// <summary>What the extra action said; null hides it.</summary>
        [ObservableProperty]
        private string? actionStatus;

        /// <summary>The badge on the extra button: true green, false red, null gray (not tried yet), like the legacy button colors.</summary>
        [ObservableProperty]
        private bool? actionOk;

        /// <summary>Runs the extra action on the value in the box (not yet saved) and shows what it said.</summary>
        [RelayCommand]
        private void RunAction()
        {
            if (_action is not null)
            {
                (ActionOk, ActionStatus) = _action((InputValue ?? string.Empty).Trim());
            }
        }

        [ObservableProperty]
        private string inputValue;

        /// <summary>The error banner's text; null hides it.</summary>
        [ObservableProperty]
        private string? errorMessage;

        // The banner goes away as soon as the value is corrected.
        partial void OnInputValueChanged(string value) => ErrorMessage = null;

        [RelayCommand]
        private void Save()
        {
            string value = (InputValue ?? string.Empty).Trim();
            if (IsRequired && value.Length == 0)
            {
                ErrorMessage = RequiredMessage;
                return;
            }

            Close(value);
        }
    }
}
