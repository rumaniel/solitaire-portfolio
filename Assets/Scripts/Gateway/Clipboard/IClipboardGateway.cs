namespace Gateway.Clipboard
{
    /// <summary>The platform clipboard.</summary>
    public interface IClipboardGateway
    {
        /// <summary>False where reading would prompt the user or is not possible.</summary>
        bool CanRead { get; }

        /// <summary>Puts text on the clipboard; false when the platform refused.</summary>
        bool Copy(string text);

        /// <summary>The clipboard text, or empty. Only meaningful when <see cref="CanRead"/>.</summary>
        string Read();
    }
}
