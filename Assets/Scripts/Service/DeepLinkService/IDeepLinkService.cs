using Model.Game;
using R3;

namespace Service.DeepLinkService
{
    /// <summary>
    /// Holds the one challenge link that is waiting for a screen to act on it.
    /// </summary>
    public interface IDeepLinkService
    {
        /// <summary>The waiting link, or null when there is none.</summary>
        ReadOnlyReactiveProperty<PendingLink> Pending { get; }

        /// <returns>The waiting link, which is cleared; null when there was none.</returns>
        PendingLink Consume();

        /// <summary>Queues a link that did not come from the system, such as a code typed in game.</summary>
        void Submit(PendingLink link);
    }
}
