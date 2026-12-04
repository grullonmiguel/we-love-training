using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WeLoveTraining.ViewModels.Dialogs
{
    /// <summary>Lets <see cref="Services.DialogService"/> hook up closing without knowing the result type.</summary>
    public interface IDialogViewModel
    {
        void AttachClose(Action<object?> close);
    }

    /// <summary>
    /// Base class for dialog view-models. Call <see cref="Close"/> with the value the caller should receive.
    /// Closing with no value (Cancel, or Esc) returns default(<typeparamref name="TResult"/>).
    /// </summary>
    public abstract partial class DialogViewModelBase<TResult> : ObservableObject, IDialogViewModel
    {
        private Action<object?>? _close;

        public abstract string Title { get; }

        void IDialogViewModel.AttachClose(Action<object?> close) => _close = close;

        protected void Close(TResult? result)
        {
            _close?.Invoke(result);
            OnClosed();
        }

        /// <summary>Called once, after the dialog closes. Override to unsubscribe from events, etc.</summary>
        protected virtual void OnClosed()
        {
        }

        [RelayCommand]
        private void Cancel() => Close(default);
    }
}
