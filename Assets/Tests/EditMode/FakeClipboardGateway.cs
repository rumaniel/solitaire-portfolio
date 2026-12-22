using Gateway.Clipboard;

namespace Tests.EditMode
{
    /// <summary>Scriptable gateway: set <see cref="CanRead"/>, <see cref="Contents"/> and <see cref="CopyResult"/>; inspect <see cref="LastCopied"/> and <see cref="ReadCount"/>.</summary>
    internal class FakeClipboardGateway : IClipboardGateway
    {
        public bool CanRead { get; set; }
        public string Contents { get; set; } = string.Empty;
        public bool CopyResult { get; set; } = true;
        public string LastCopied { get; private set; }
        public int ReadCount { get; private set; }

        public bool Copy(string text)
        {
            LastCopied = text;
            return CopyResult;
        }

        public string Read()
        {
            ReadCount++;
            return Contents;
        }
    }
}
