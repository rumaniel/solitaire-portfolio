using Gateway.Clipboard;
using Service.GameService;

namespace Service.ClipboardService
{
    public sealed class ClipboardService : IClipboardService
    {
        private readonly IClipboardGateway gateway;

        public ClipboardService(IClipboardGateway gateway) => this.gateway = gateway;

        public bool Copy(string text) => gateway.Copy(text);

        public string ReadGameCodeOrEmpty()
            => gateway.CanRead ? (GameCode.FindFirst(gateway.Read()) ?? string.Empty) : string.Empty;
    }
}
