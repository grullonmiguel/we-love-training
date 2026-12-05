namespace WeLoveTraining.Services.Interfaces;

/// <summary>
/// What happened to an imported file. <see cref="AlreadyImportedAt"/> is set when the same file (same content) was imported
/// before, in which case nothing was copied.
/// </summary>
public sealed record ImportResult(string StoredName, DateTime? AlreadyImportedAt);

/// <summary>
/// Keeps the original files she imports (Cronometer exports now, Hevy downloads later) unchanged in the imports folder,
/// so the database can always be rebuilt from them.
/// </summary>
public interface IImportService
{
    /// <summary>The folder holding the originals.</summary>
    string ImportsFolder { get; }

    /// <summary>
    /// Copies <paramref name="path"/> into the imports folder and records it, unless the same content was imported before.
    /// Throws <see cref="InvalidDataException"/> with a message for her when the file can't be a Cronometer export (empty, too large).
    /// </summary>
    ImportResult SaveOriginal(string source, string path);
}
