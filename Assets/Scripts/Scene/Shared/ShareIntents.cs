using UnityEngine.Networking;

namespace Scene.Shared
{
    /// <summary>Web addresses that hand a share text to another app.</summary>
    public static class ShareIntents
    {
        /// <summary>The X (Twitter) compose page with <paramref name="text"/> filled in.</summary>
        public static string TwitterUrl(string text) => "https://twitter.com/intent/tweet?text=" + UnityWebRequest.EscapeURL(text);
    }
}
