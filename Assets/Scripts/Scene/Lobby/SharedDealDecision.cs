using System.Collections.Generic;
using System.Linq;
using Gateway.Snapshot;
using Model.Game;

namespace Scene.Lobby
{
    public enum SharedDealAction
    {
        UpdateApp,
        StartNow,
        Ask,
    }

    /// <summary>What the Lobby does with a shared deal: start it, ask about the saved game it would replace, or say the app is too old.</summary>
    public static class SharedDealDecision
    {
        /// <param name="playableKeys">The (game, variant) keys of the Lobby tiles that can be played.</param>
        /// <param name="savedElapsed">Saved games by key, with their elapsed seconds.</param>
        public static SharedDealAction Decide(PendingLink link, IReadOnlyCollection<SnapshotKey> playableKeys,
            IReadOnlyDictionary<SnapshotKey, float> savedElapsed)
        {
            if (link.Kind == PendingLinkKind.Unknown)
                return SharedDealAction.UpdateApp;

            var key = new SnapshotKey(link.GameType, link.Variant);
            if (!playableKeys.Contains(key))
                return SharedDealAction.UpdateApp;

            return savedElapsed.ContainsKey(key) ? SharedDealAction.Ask : SharedDealAction.StartNow;
        }
    }
}
