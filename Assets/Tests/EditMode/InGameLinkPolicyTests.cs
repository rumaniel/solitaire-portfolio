using Model.Game;
using NUnit.Framework;
using Scene.Shared;

namespace Tests.EditMode
{
    [TestFixture]
    public class InGameLinkPolicyTests
    {
        private static readonly PendingLink KlondikeOneDeal = PendingLink.Deal(GameType.Klondike, 1, 42, "KLO-0000002A");

        [Test]
        public void Null_None()
        {
            Assert.AreEqual(InGameLinkAction.None, InGameLinkPolicy.Decide(null, isNavigating: false));
        }

        [Test]
        public void Deal_ReturnToLobby()
        {
            Assert.AreEqual(InGameLinkAction.ReturnToLobby, InGameLinkPolicy.Decide(KlondikeOneDeal, isNavigating: false));
        }

        [Test]
        public void Unknown_ToastUpdateApp()
        {
            Assert.AreEqual(InGameLinkAction.ToastUpdateApp, InGameLinkPolicy.Decide(PendingLink.Unknown, isNavigating: false));
        }

        [Test]
        public void Deal_WhileNavigating_None()
        {
            Assert.AreEqual(InGameLinkAction.None, InGameLinkPolicy.Decide(KlondikeOneDeal, isNavigating: true));
        }

        [Test]
        public void Unknown_WhileNavigating_None()
        {
            Assert.AreEqual(InGameLinkAction.None, InGameLinkPolicy.Decide(PendingLink.Unknown, isNavigating: true));
        }
    }
}
