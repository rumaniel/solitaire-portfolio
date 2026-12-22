using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Editor.Trailer
{
    /// <summary>Plays moves at a fixed pace of game time, so a recording shows each card travel.</summary>
    public static class TrailerPace
    {
        /// <summary>Waits <paramref name="leadSeconds"/>, then calls <paramref name="step"/> once every <paramref name="secondsPerStep"/> until it returns false or <paramref name="maxSteps"/> calls have made a move, then waits <paramref name="holdSeconds"/>.</summary>
        /// <returns>The number of steps that made a move.</returns>
        public static async UniTask<int> RunAsync(Func<bool> step, float leadSeconds, float secondsPerStep, int maxSteps,
            float holdSeconds, CancellationToken ct = default)
        {
            // Game time, not wall time: under the Recorder's constant frame rate one recorded frame is 1/30 s of it.
            await WaitAsync(leadSeconds, ct);
            int steps = 0;
            while ((steps < maxSteps) && step())
            {
                steps++;
                await WaitAsync(secondsPerStep, ct);
            }
            await WaitAsync(holdSeconds, ct);
            return steps;
        }

        private static UniTask WaitAsync(float seconds, CancellationToken ct)
        {
            return (seconds > 0f)
                ? UniTask.Delay(TimeSpan.FromSeconds(seconds), DelayType.DeltaTime, PlayerLoopTiming.Update, ct)
                : UniTask.CompletedTask;
        }
    }
}
