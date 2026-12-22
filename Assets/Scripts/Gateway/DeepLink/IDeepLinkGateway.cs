using R3;

namespace Gateway.DeepLink
{
    /// <summary>
    /// Where opened links come from: the URL the app was launched with, and links opened while it runs.
    /// </summary>
    public interface IDeepLinkGateway
    {
        /// <summary>The link the app was launched with, or empty.</summary>
        string ColdStartUrl { get; }

        Observable<string> OnLinkActivated { get; }

        /// <summary>
        /// The last launch URL already acted on. Android can re-deliver the original intent when the app is
        /// reopened from recents, so the launch URL must not be treated as new each time.
        /// </summary>
        string LastHandledColdStartUrl { get; set; }
    }
}
