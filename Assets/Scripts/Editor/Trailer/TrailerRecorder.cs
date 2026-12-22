using System;
using System.IO;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace Editor.Trailer
{
    /// <summary>Records the Game view for the store trailer: 1080×1920 at a constant, capped 30 fps, ProRes 422 HQ, no audio.</summary>
    public static class TrailerRecorder
    {
        public const int Width = 1080;
        public const int Height = 1920;
        public const float FrameRate = 30f;

        // The controller has to outlive the uloop call that started it, so it lives for the Play session here.
        private static RecorderController controller;
        private static string currentPath;

        public static bool IsRecording => (controller != null) && controller.IsRecording();

        /// <summary>The Recorder settings for one clip written to <paramref name="outputPathWithoutExtension"/> (the Recorder adds ".mov").</summary>
        public static RecorderControllerSettings CreateSettings(string outputPathWithoutExtension)
        {
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "Trailer clip";
            movie.Enabled = true;
            movie.EncoderSettings = new ProResEncoderSettings { Format = ProResEncoderSettings.OutputFormat.ProRes422HQ };
            movie.CaptureAudio = false;
            movie.CaptureAlpha = false;
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = Width, OutputHeight = Height };
            movie.OutputFile = outputPathWithoutExtension;

            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRatePlayback = FrameRatePlayback.Constant;
            settings.FrameRate = FrameRate;
            settings.CapFrameRate = true;
            settings.ExitPlayMode = false;
            return settings;
        }

        /// <summary>Starts recording one clip; throws if a clip is already recording or the Recorder refuses to start.</summary>
        public static void Begin(string outputPathWithoutExtension)
        {
            if (IsRecording) throw new InvalidOperationException("already recording");
            Directory.CreateDirectory(Path.GetDirectoryName(outputPathWithoutExtension) ?? ".");
            controller = new RecorderController(CreateSettings(outputPathWithoutExtension));
            controller.PrepareRecording();
            if (!controller.StartRecording()) throw new InvalidOperationException("the Recorder did not start");
            currentPath = outputPathWithoutExtension + ".mov";
        }

        /// <returns>The full path of the clip just written.</returns>
        public static string End()
        {
            if (!IsRecording) throw new InvalidOperationException("not recording");
            controller.StopRecording();
            controller = null;
            return currentPath;
        }
    }
}
