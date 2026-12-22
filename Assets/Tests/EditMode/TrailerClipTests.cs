using System;
using NUnit.Framework;
using Editor.Trailer;

namespace Tests.EditMode
{
    [TestFixture]
    public class TrailerClipTests
    {
        [TearDown]
        public void TearDown() => TrailerClip.SetStatusForTest("idle");

        [Test]
        public void Record_WhileRecording_Throws()
        {
            TrailerClip.SetStatusForTest("recording");
            var e = Assert.Throws<InvalidOperationException>(
                () => TrailerClip.Record("/tmp/trailer-test", "01-hook", () => false, 0f, 0.4f, 1, 0f));
            Assert.AreEqual("already recording", e.Message);
            Assert.AreEqual("recording", TrailerClip.Status);
        }

        [Test]
        public void TrailerTypes_NamespaceMirrorsTheirFolder()
        {
            // CLAUDE.md: the namespace mirrors the folder (Assets/Scripts/Editor/Trailer/).
            foreach (var type in new[] { typeof(TrailerClip), typeof(TrailerPace), typeof(TrailerRecorder), typeof(TrailerSoundLog) })
                Assert.AreEqual("Editor.Trailer", type.Namespace, type.Name);
        }

        [Test]
        public void Abort_AfterAFinishedClip_ResetsToIdle()
        {
            // A finished clip's OK must not answer for the next run's clip.
            TrailerClip.SetStatusForTest("OK clip=/tmp/x.mov sounds=0 steps=0");
            TrailerClip.Abort();
            Assert.AreEqual("idle", TrailerClip.Status);
        }
    }
}
