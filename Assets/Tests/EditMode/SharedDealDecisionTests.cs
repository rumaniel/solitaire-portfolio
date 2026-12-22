using System.Collections.Generic;
using Gateway.Snapshot;
using Model.Game;
using NUnit.Framework;
using Scene.Lobby;
using Service.RouteService;

namespace Tests.EditMode
{
    [TestFixture]
    public class SharedDealDecisionTests
    {
        private static readonly SnapshotKey KlondikeOne = new(GameType.Klondike, 1);
        private static readonly SnapshotKey KlondikeThree = new(GameType.Klondike, 3);
        private static readonly SnapshotKey Pyramid = new(GameType.Pyramid, 1);

        private static readonly PendingLink KlondikeOneDeal = PendingLink.Deal(GameType.Klondike, 1, 42, "KLO-0000002A");

        private readonly IReadOnlyCollection<SnapshotKey> playable = new HashSet<SnapshotKey> { KlondikeOne, KlondikeThree, Pyramid };

        [Test]
        public void Unknown_UpdateApp()
        {
            var action = SharedDealDecision.Decide(PendingLink.Unknown, playable, new Dictionary<SnapshotKey, float>());

            Assert.AreEqual(SharedDealAction.UpdateApp, action);
        }

        [Test]
        public void NotPlayable_UpdateApp()
        {
            var spider = PendingLink.Deal(GameType.Spider, 1, 42, "SPI-0000002A");

            var action = SharedDealDecision.Decide(spider, playable, new Dictionary<SnapshotKey, float>());

            Assert.AreEqual(SharedDealAction.UpdateApp, action);
        }

        [Test]
        public void NoSave_StartNow()
        {
            var action = SharedDealDecision.Decide(KlondikeOneDeal, playable, new Dictionary<SnapshotKey, float>());

            Assert.AreEqual(SharedDealAction.StartNow, action);
        }

        [Test]
        public void SaveForSameKey_Ask()
        {
            var saved = new Dictionary<SnapshotKey, float> { { KlondikeOne, 400f } };

            var action = SharedDealDecision.Decide(KlondikeOneDeal, playable, saved);

            Assert.AreEqual(SharedDealAction.Ask, action);
        }

        [Test]
        public void SaveForOtherVariant_StartNow()
        {
            var saved = new Dictionary<SnapshotKey, float> { { KlondikeThree, 400f } };

            var action = SharedDealDecision.Decide(KlondikeOneDeal, playable, saved);

            Assert.AreEqual(SharedDealAction.StartNow, action);
        }

        [Test]
        public void DailySaveOnly_StartNow()
        {
            var saved = new Dictionary<SnapshotKey, float>
            {
                { new SnapshotKey(GameType.Klondike, 1, GameRouteParams.ModeDaily), 400f },
            };

            var action = SharedDealDecision.Decide(KlondikeOneDeal, playable, saved);

            Assert.AreEqual(SharedDealAction.StartNow, action);
        }
    }
}
