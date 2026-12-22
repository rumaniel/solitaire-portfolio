using System;
using Model.Game;
using Service.GameService;

namespace Service.DeepLinkService
{
    /// <summary>
    /// Turns an opened URL into a <see cref="PendingLink"/>.
    /// </summary>
    public static class DeepLinkParser
    {
        private const string Host = "www.mangru.dev";
        private const string ChallengePath = "/deeplink/solitaire/play/";
        private const string CodeKey = "c";

        /// <returns>
        /// null when the URL is not a challenge link of ours, <see cref="PendingLink.Unknown"/> when it is
        /// but carries no readable code, otherwise the deal it opens.
        /// </returns>
        public static PendingLink Parse(string url)
        {
            if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
                return null;

            if (uri.Scheme != Uri.UriSchemeHttps
                || !string.Equals(uri.Host, Host, StringComparison.OrdinalIgnoreCase)
                || (uri.AbsolutePath != ChallengePath))
                return null;

            var raw = FindQueryValue(uri.Query, CodeKey);
            var decoded = raw == null ? null : GameCode.Decode(raw);
            if (decoded == null)
                return PendingLink.Unknown;

            var (gameType, variant, seed) = decoded.Value;
            return PendingLink.Deal(gameType, variant, seed, GameCode.Encode(gameType, variant, seed));
        }

        private static string FindQueryValue(string query, string key)
        {
            foreach (var pair in query.TrimStart('?').Split('&'))
            {
                var separator = pair.IndexOf('=');
                if (separator < 0)
                    continue;

                if (Uri.UnescapeDataString(pair.Substring(0, separator)) == key)
                    return Uri.UnescapeDataString(pair.Substring(separator + 1));
            }

            return null;
        }
    }
}
