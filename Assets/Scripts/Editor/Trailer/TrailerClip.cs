using System;
using System.IO;
using Cysharp.Threading.Tasks;

namespace Editor.Trailer
{
    /// <summary>Records one trailer clip start to finish inside the game, so nothing outside calls in while it records.</summary>
    public static class TrailerClip
    {
        /// <summary>"idle", "recording", "OK clip=&lt;path&gt; sounds=&lt;n&gt; steps=&lt;k&gt;" or "failed: &lt;message&gt;".</summary>
        public static string Status { get; private set; } = "idle";

        /// <summary>Starts recording <c>&lt;rawDir&gt;/&lt;name&gt;.mov</c> and its sound log, plays <paramref name="step"/> at a pace of game time (see <see cref="TrailerPace.RunAsync"/>), then stops both and writes <c>&lt;name&gt;.sounds.json</c>; poll <see cref="Status"/>.</summary>
        public static void Record(string rawDir, string name, Func<bool> step, float leadSeconds, float secondsPerStep,
            int maxSteps, float holdSeconds)
        {
            if (Status == "recording") throw new InvalidOperationException("already recording");
            Status = "recording";
            try
            {
                TrailerSoundLog.Begin();
                TrailerRecorder.Begin(Path.Combine(rawDir, name));
            }
            catch (Exception e)
            {
                Abort();
                Status = "failed: " + e.Message;
                throw;
            }
            RunAsync(rawDir, name, step, leadSeconds, secondsPerStep, maxSteps, holdSeconds).Forget();
        }

        /// <summary>Stops a recording and the sound log if either is running, for a capture that is giving up or starting; a clip cut short reads "failed: aborted", anything else "idle".</summary>
        public static void Abort()
        {
            if (TrailerRecorder.IsRecording) TrailerRecorder.End();
            TrailerSoundLog.End();
            Status = (Status == "recording") ? "failed: aborted" : "idle";
        }

        internal static void SetStatusForTest(string status) => Status = status;

        private static async UniTaskVoid RunAsync(string rawDir, string name, Func<bool> step, float leadSeconds,
            float secondsPerStep, int maxSteps, float holdSeconds)
        {
            try
            {
                int steps = await TrailerPace.RunAsync(step, leadSeconds, secondsPerStep, maxSteps, holdSeconds);
                var clip = TrailerRecorder.End();
                var sounds = TrailerSoundLog.End();
                File.WriteAllText(Path.Combine(rawDir, name + ".sounds.json"), TrailerSoundLog.ToJson(sounds));
                Status = "OK clip=" + clip + " sounds=" + sounds.Count + " steps=" + steps;
            }
            catch (Exception e)
            {
                Abort();
                Status = "failed: " + e.Message;
            }
        }
    }
}
