using System.Collections.Generic;
using NUnit.Framework;
using Editor.Trailer;

namespace Tests.EditMode
{
    [TestFixture]
    public class TrailerSoundLogTests
    {
        private readonly object playerA = new();
        private readonly object playerB = new();

        [Test]
        public void ToJson_WritesClipAndGameSeconds()
        {
            var json = TrailerSoundLog.ToJson(new List<(string clip, double seconds)>
            {
                ("card-slide-5", 1.2334),
                ("melody-pitchup-2", 2.5),
            });
            Assert.AreEqual("[{\"clip\":\"card-slide-5\",\"t\":1.233},{\"clip\":\"melody-pitchup-2\",\"t\":2.500}]", json);
        }

        [Test]
        public void ToJson_EmptyLog_IsEmptyArray()
        {
            Assert.AreEqual("[]", TrailerSoundLog.ToJson(new List<(string clip, double seconds)>()));
        }

        [Test]
        public void PickStarted_NewPlayer_LogsItsClip()
        {
            var last = new Dictionary<string, object>();
            var players = new List<(object, string, int)> { (playerA, "melody-pitchup-1", 0) };
            Assert.AreEqual("melody-pitchup-1", TrailerSoundLog.PickStarted("card.foundation_place", players, last));

            players.Add((playerB, "melody-pitchup-2", 0));
            Assert.AreEqual("melody-pitchup-2", TrailerSoundLog.PickStarted("card.foundation_place", players, last));
        }

        [Test]
        public void PickStarted_SamePlayerStillPlaying_LogsNothing()
        {
            var last = new Dictionary<string, object>();
            TrailerSoundLog.PickStarted("ui.click", new List<(object, string, int)> { (playerA, "click5", 0) }, last);
            // A FirstN policy refused the second play, so the list still ends with the player that is mid-clip.
            Assert.IsNull(TrailerSoundLog.PickStarted("ui.click", new List<(object, string, int)> { (playerA, "click5", 4410) }, last));
        }

        [Test]
        public void PickStarted_PooledPlayerRestarted_LogsAgain()
        {
            var last = new Dictionary<string, object>();
            TrailerSoundLog.PickStarted("card.place", new List<(object, string, int)> { (playerA, "card-place-2", 0) }, last);
            Assert.AreEqual("card-place-2",
                TrailerSoundLog.PickStarted("card.place", new List<(object, string, int)> { (playerA, "card-place-2", 0) }, last));
        }

        [Test]
        public void PickStarted_NoPlayers_LogsNothing()
        {
            Assert.IsNull(TrailerSoundLog.PickStarted("game.win", new List<(object, string, int)>(), new Dictionary<string, object>()));
        }
    }
}
