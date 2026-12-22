namespace Service.ClipboardService
{
    public interface IClipboardService
    {
        /// <summary>Copies text; false when the platform refused, so callers skip their "copied" feedback.</summary>
        bool Copy(string text);

        /// <summary>The first game code in the clipboard (upper-cased), or empty when none or reading is unavailable.</summary>
        string ReadGameCodeOrEmpty();
    }
}
