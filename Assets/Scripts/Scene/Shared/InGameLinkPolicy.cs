using Model.Game;

namespace Scene.Shared
{
    public enum InGameLinkAction
    {
        None,
        ReturnToLobby,
        ToastUpdateApp,
    }

    /// <summary>What a game screen does with a waiting link: a deal goes back to the Lobby, which asks about the saved game; a link the app can't read is toasted in place.</summary>
    public static class InGameLinkPolicy
    {
        /// <param name="isNavigating">True while a scene change is in flight; the link waits until it ends, then is decided again.</param>
        public static InGameLinkAction Decide(PendingLink link, bool isNavigating)
        {
            if ((link == null) || isNavigating)
                return InGameLinkAction.None;

            return (link.Kind == PendingLinkKind.Unknown) ? InGameLinkAction.ToastUpdateApp : InGameLinkAction.ReturnToLobby;
        }
    }
}
