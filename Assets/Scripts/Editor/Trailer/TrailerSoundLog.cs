using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Audio;
using R3;
using Service.AudioService;
using UnityEngine;
using VContainer;

namespace Editor.Trailer
{
    /// <summary>Logs every sound clip the game actually starts while a trailer clip records, with its game time.</summary>
    public static class TrailerSoundLog
    {
        private static readonly List<(string clip, double seconds)> entries = new();
        private static readonly Dictionary<string, object> lastLogged = new();
        private static IDisposable subscription;
        private static double startTime;

        /// <summary>Starts logging; the time base is the game time now.</summary>
        public static void Begin()
        {
            if (subscription != null) throw new InvalidOperationException("sound log already running");
            var system = UnityEngine.Object.FindFirstObjectByType<AudioSystem>();
            if (system == null) throw new InvalidOperationException("no AudioSystem");
            var scope = UnityEngine.Object.FindFirstObjectByType<App.AppLifetimeScope>();
            if (scope == null) throw new InvalidOperationException("no AppLifetimeScope");

            // A key can rotate through several clips (Sequential), so the clip is read from the player AudioSystem just
            // started, which it appends to its private per-key list. This handler subscribes after AudioSystem, so the
            // player is already there when it runs.
            var players = (Dictionary<string, List<AudioSourcePlayer>>)typeof(AudioSystem)
                .GetField("activePlayers", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(system);
            entries.Clear();
            lastLogged.Clear();
            startTime = Time.timeAsDouble;
            subscription = scope.Container.Resolve<IAudioService>().OnPlay
                .Subscribe(played => Log(played.key, players));
        }

        /// <returns>Every clip started since <see cref="Begin"/>, in order.</returns>
        public static IReadOnlyList<(string clip, double seconds)> End()
        {
            subscription?.Dispose();
            subscription = null;
            return entries.ToList();
        }

        /// <summary>The log as <c>[{"clip":"card-slide-5","t":1.233},…]</c>, seconds to 3 decimals.</summary>
        public static string ToJson(IReadOnlyList<(string clip, double seconds)> log)
        {
            var items = log.Select(e => "{\"clip\":\"" + e.clip.Replace("\\", "\\\\").Replace("\"", "\\\"")
                + "\",\"t\":" + e.seconds.ToString("F3", CultureInfo.InvariantCulture) + "}");
            return "[" + string.Join(",", items) + "]";
        }

        /// <summary>The clip of the player that just started for <paramref name="key"/>, or null when nothing started.</summary>
        /// <param name="players">The key's active players, oldest first: (player, clip name, playback position in samples).</param>
        /// <param name="last">The player logged last per key; updated when a clip is picked.</param>
        internal static string PickStarted(string key, IReadOnlyList<(object player, string clip, int timeSamples)> players,
            IDictionary<string, object> last)
        {
            if (players.Count == 0) return null;
            var newest = players[players.Count - 1];
            if (newest.clip == null) return null;
            // The same player still last and already playing means a duplicate policy refused this play.
            bool alreadyLogged = last.TryGetValue(key, out var previous) && ReferenceEquals(previous, newest.player);
            if (alreadyLogged && (newest.timeSamples > 0)) return null;
            last[key] = newest.player;
            return newest.clip;
        }

        private static void Log(string key, Dictionary<string, List<AudioSourcePlayer>> players)
        {
            if (!players.TryGetValue(key, out var list)) return;
            var snapshot = list.Select(p => ((object)p, (p.Source.clip != null) ? p.Source.clip.name : null, p.Source.timeSamples))
                .ToList();
            var clip = PickStarted(key, snapshot, lastLogged);
            if (clip != null) entries.Add((clip, Time.timeAsDouble - startTime));
        }
    }
}
