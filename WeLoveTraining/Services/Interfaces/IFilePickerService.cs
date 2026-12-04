namespace WeLoveTraining.Services.Interfaces
{
    /// <summary>Lets the operator pick a file, so view-models never open dialogs themselves.</summary>
    public interface IFilePickerService
    {
        /// <summary>The chosen file's full path, or null when the operator cancels.</summary>
        /// <param name="filter">A standard filter string, e.g. "Excel workbooks (*.xlsx)|*.xlsx".</param>
        string? PickFile(string title, string filter, string? initialDirectory = null);

        /// <summary>Where to save a new file, or null when the operator cancels. Asks before replacing an existing file.</summary>
        string? PickSaveFile(string title, string filter, string suggestedFileName, string? initialDirectory = null);
    }
}
