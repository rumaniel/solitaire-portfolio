using R3;

namespace Gateway.DeepLink
{
    /// <summary>For platforms and the Editor, where no link ever opens the app.</summary>
    public sealed class NoopDeepLinkGateway : IDeepLinkGateway
    {
        public string ColdStartUrl => string.Empty;
        public Observable<string> OnLinkActivated => Observable.Empty<string>();
        public string LastHandledColdStartUrl { get; set; }
    }
}
