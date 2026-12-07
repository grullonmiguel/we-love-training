using System.Text.RegularExpressions;

namespace WeLoveTraining.Helpers;

/// <summary>Finds the video link in an exercise's notes (Hevy keeps it as plain text).</summary>
public static partial class NoteLinks
{
    [GeneratedRegex(@"https?://\S+", RegexOptions.IgnoreCase)]
    private static partial Regex WebLink();

    /// <summary>
    /// The first web link in the notes, and the notes without it (null when nothing else is left). Only http and https,
    /// so opening the link can never start a program or a file.
    /// </summary>
    public static (string? Text, Uri? Link) Split(string? notes)
    {
        var text = notes?.Trim() ?? string.Empty;
        Uri? link = null;
        if (WebLink().Match(text) is { Success: true } match)
        {
            // Punctuation right after a link belongs to the sentence.
            var url = match.Value.TrimEnd('.', ',', ';', ':', ')', ']');
            if (Uri.TryCreate(url, UriKind.Absolute, out link))
            {
                text = text.Remove(match.Index, url.Length).Trim();
            }
        }

        return (text.Length == 0 ? null : text, link);
    }
}
