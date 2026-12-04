using Microsoft.Win32;
using System.IO;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services
{
    /// <summary>The Windows open-file and save-file dialogs.</summary>
    public sealed class FilePickerService : IFilePickerService
    {
        public string? PickFile(string title, string filter, string? initialDirectory = null)
        {
            var dialog = new OpenFileDialog
            {
                Title = title,
                Filter = filter,
                CheckFileExists = true,
                InitialDirectory = ExistingOrEmpty(initialDirectory),
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        public string? PickSaveFile(string title, string filter, string suggestedFileName, string? initialDirectory = null)
        {
            var dialog = new SaveFileDialog
            {
                Title = title,
                Filter = filter,
                FileName = suggestedFileName,
                OverwritePrompt = true,
                InitialDirectory = ExistingOrEmpty(initialDirectory),
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        private static string ExistingOrEmpty(string? directory) =>
            directory is not null && Directory.Exists(directory) ? directory : string.Empty;
    }
}
