using R3;
using UnityEngine;

namespace Gateway.DeepLink
{
    /// <summary>Unity's own deep-link hooks: <see cref="Application.absoluteURL"/> and <see cref="Application.deepLinkActivated"/>.</summary>
    public sealed class UnityDeepLinkGateway : IDeepLinkGateway
    {
        private const string LastHandledKey = "deeplink.last_cold_start_url";

        public string ColdStartUrl => Application.absoluteURL;

        public Observable<string> OnLinkActivated { get; } = Observable.FromEvent<string>(
            handler => Application.deepLinkActivated += handler,
            handler => Application.deepLinkActivated -= handler);

        public string LastHandledColdStartUrl
        {
            get => PlayerPrefs.GetString(LastHandledKey, string.Empty);
            set
            {
                PlayerPrefs.SetString(LastHandledKey, value ?? string.Empty);
                PlayerPrefs.Save();
            }
        }
    }
}
