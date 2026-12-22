using System.Linq;
using NUnit.Framework;
using Editor.Trailer;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;

namespace Tests.EditMode
{
    [TestFixture]
    public class TrailerRecorderTests
    {
        private const string OutputPath = "/tmp/trailer-test/01-hook";

        private static MovieRecorderSettings OnlyMovieRecorder(RecorderControllerSettings settings)
        {
            var recorders = settings.RecorderSettings.ToList();
            Assert.AreEqual(1, recorders.Count);
            Assert.IsTrue(recorders[0].Enabled);
            return (MovieRecorderSettings)recorders[0];
        }

        [Test]
        public void CreateSettings_Is30FpsConstantCapped()
        {
            var settings = TrailerRecorder.CreateSettings(OutputPath);
            Assert.AreEqual(30f, settings.FrameRate);
            Assert.AreEqual(FrameRatePlayback.Constant, settings.FrameRatePlayback);
            Assert.IsTrue(settings.CapFrameRate);
            Assert.IsFalse(settings.ExitPlayMode);
        }

        [Test]
        public void CreateSettings_RecordsTheGameViewAt1080x1920()
        {
            var movie = OnlyMovieRecorder(TrailerRecorder.CreateSettings(OutputPath));
            var input = movie.ImageInputSettings as GameViewInputSettings;
            Assert.IsNotNull(input);
            Assert.AreEqual(1080, input.OutputWidth);
            Assert.AreEqual(1920, input.OutputHeight);
        }

        [Test]
        public void CreateSettings_EncodesProRes422HQWithoutAudioOrAlpha()
        {
            var movie = OnlyMovieRecorder(TrailerRecorder.CreateSettings(OutputPath));
            var encoder = movie.EncoderSettings as ProResEncoderSettings;
            Assert.IsNotNull(encoder);
            Assert.AreEqual(ProResEncoderSettings.OutputFormat.ProRes422HQ, encoder.Format);
            Assert.IsFalse(movie.CaptureAudio);
            Assert.IsFalse(movie.CaptureAlpha);
        }

        [Test]
        public void CreateSettings_WritesWhereAsked()
        {
            var movie = OnlyMovieRecorder(TrailerRecorder.CreateSettings(OutputPath));
            Assert.AreEqual(OutputPath, movie.OutputFile);
        }
    }
}
