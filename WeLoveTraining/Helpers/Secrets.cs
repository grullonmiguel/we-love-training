using System.Security.Cryptography;
using System.Text;

namespace WeLoveTraining.Helpers;

/// <summary>
/// Encrypts API keys with Windows DPAPI for the current Windows user, so settings.json never holds them as plain text.
/// Only the same user on the same computer can decrypt them: after moving to another computer, keys are entered again.
/// </summary>
public static class Secrets
{
    public static string? Protect(string? value) =>
        string.IsNullOrEmpty(value)
            ? null
            : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser));

    /// <summary>Returns the key, or an empty string when there is none or it was encrypted on another computer or user.</summary>
    public static string Unprotect(string? protectedValue)
    {
        if (string.IsNullOrEmpty(protectedValue))
        {
            return string.Empty;
        }

        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(protectedValue), null, DataProtectionScope.CurrentUser));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return string.Empty;
        }
    }
}
