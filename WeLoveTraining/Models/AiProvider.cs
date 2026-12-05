namespace WeLoveTraining.Models;

/// <summary>Where the AI coach runs. Only the choice is stored for now; nothing is sent anywhere yet.</summary>
public enum AiProvider
{
    /// <summary>She copies the summary into her own Gemini app; no key needed.</summary>
    CopyPaste,

    /// <summary>The app calls the Gemini API with her key (paid tier).</summary>
    GeminiApi,

    /// <summary>A model running on this computer; nothing leaves it.</summary>
    LocalModel,
}
