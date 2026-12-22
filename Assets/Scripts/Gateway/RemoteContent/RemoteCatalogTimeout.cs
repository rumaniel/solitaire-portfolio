using System;
using System.IO;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;

namespace Gateway.RemoteContent
{
    /// <summary>
    /// Puts a total-time limit on the remote content catalog (<c>catalog_*.bin</c>) download.
    /// Addressables 2.4.1 applies <c>CatalogRequestsTimeout</c> to the remote <c>.hash</c> only: with
    /// binary catalogs the main catalog location carries no load options, so the <c>.bin</c> request
    /// gets no timeout and a stalled connection holds Addressables initialization (and app startup) forever.
    /// </summary>
    public static class RemoteCatalogTimeout
    {
        /// <summary>Total seconds allowed for one remote catalog download (Addressables retries once).</summary>
        public const int TimeoutSeconds = 20;

        private const string CatalogFilePrefix = "catalog";
        private const string CatalogFileExtension = ".bin";

        /// <summary>True for a remote http(s) <c>catalog*.bin</c> request that has no timeout yet.</summary>
        public static bool NeedsTimeout(string url, int currentTimeoutSeconds)
        {
            if (currentTimeoutSeconds > 0) return false;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
            if ((uri.Scheme != Uri.UriSchemeHttp) && (uri.Scheme != Uri.UriSchemeHttps)) return false;

            var fileName = Path.GetFileName(uri.AbsolutePath);
            return fileName.StartsWith(CatalogFilePrefix, StringComparison.Ordinal)
                && fileName.EndsWith(CatalogFileExtension, StringComparison.Ordinal);
        }

        // BeforeSceneLoad runs ahead of every Addressables consumer (Localization init in AppPresenter.Start).
        // Remove-then-add keeps the hook single when the domain is not reloaded between play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            Addressables.WebRequestOverride -= ApplyTimeout;
            Addressables.WebRequestOverride += ApplyTimeout;
        }

        private static void ApplyTimeout(UnityWebRequest request)
        {
            if (NeedsTimeout(request.url, request.timeout)) request.timeout = TimeoutSeconds;
        }
    }
}
