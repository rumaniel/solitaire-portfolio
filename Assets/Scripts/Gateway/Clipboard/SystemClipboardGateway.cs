using UnityEngine;

namespace Gateway.Clipboard
{
    /// <summary>The Editor and native players, where <see cref="GUIUtility.systemCopyBuffer"/> is the OS clipboard.</summary>
    public sealed class SystemClipboardGateway : IClipboardGateway
    {
        public bool CanRead => true;

        public bool Copy(string text)
        {
            GUIUtility.systemCopyBuffer = text;
            return true;
        }

        public string Read() => GUIUtility.systemCopyBuffer;
    }
}
