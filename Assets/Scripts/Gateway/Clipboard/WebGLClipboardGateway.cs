#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine;

namespace Gateway.Clipboard
{
    /// <summary>
    /// The browser clipboard. Copy goes through the jslib; reading is off because it shows a browser permission prompt.
    /// </summary>
    public sealed class WebGLClipboardGateway : IClipboardGateway
    {
        [DllImport("__Internal")]
        private static extern int ClipboardBridge_Copy(string text);

        public bool CanRead => false;

        public bool Copy(string text)
        {
            var result = ClipboardBridge_Copy(text);
            if (result == 0)
                Debug.LogWarning("[Clipboard] The browser refused the copy.");
            return result != 0;
        }

        public string Read() => string.Empty;
    }
}
#endif
