using Gateway.DeepLink;
using R3;

namespace Tests.EditMode
{
    /// <summary>Scriptable gateway: set <see cref="ColdStartUrl"/> before building the service, push warm links with <see cref="Activate"/>.</summary>
    internal class FakeDeepLinkGateway : IDeepLinkGateway
    {
        private readonly Subject<string> activated = new();

        public string ColdStartUrl { get; set; }
        public string LastHandledColdStartUrl { get; set; }
        public Observable<string> OnLinkActivated => activated;

        public void Activate(string url) => activated.OnNext(url);
    }
}
