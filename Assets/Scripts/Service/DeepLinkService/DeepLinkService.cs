using System;
using Gateway.DeepLink;
using Model.Game;
using R3;

namespace Service.DeepLinkService
{
    /// <summary>Holds the one link waiting to be acted on, from a cold start, a running-app activation or a typed code.</summary>
    public sealed class DeepLinkService : IDeepLinkService, IDisposable
    {
        private readonly IDeepLinkGateway gateway;
        private readonly ReactiveProperty<PendingLink> pending = new();
        private readonly IDisposable activatedSubscription;

        public ReadOnlyReactiveProperty<PendingLink> Pending => pending;

        public DeepLinkService(IDeepLinkGateway gateway)
        {
            this.gateway = gateway;
            HandleColdStart(gateway.ColdStartUrl);
            activatedSubscription = gateway.OnLinkActivated.Subscribe(url => Accept(url));
        }

        public PendingLink Consume()
        {
            var link = pending.Value;
            pending.Value = null;
            return link;
        }

        public void Submit(PendingLink link) => pending.Value = link;

        public void Dispose()
        {
            activatedSubscription.Dispose();
            pending.Dispose();
        }

        private void HandleColdStart(string url)
        {
            if (string.IsNullOrEmpty(url) || (url == gateway.LastHandledColdStartUrl))
                return;

            if (Accept(url))
                gateway.LastHandledColdStartUrl = url;
        }

        private bool Accept(string url)
        {
            var link = DeepLinkParser.Parse(url);
            if (link is null)
                return false;

            pending.Value = link;
            return true;
        }
    }
}
