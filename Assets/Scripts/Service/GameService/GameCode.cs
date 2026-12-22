using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Model.Game;

namespace Service.GameService
{
    /// <summary>
    /// Encodes and decodes a (GameType, variant, seed) deal into a short shareable code.
    /// <br/>Format: <c>{PREFIX}-{HEX_SEED}</c>
    /// <br/>Example: <c>KLO-A3F7B2C1</c> (Klondike Draw 1), <c>KL3-A3F7B2C1</c> (Klondike Draw 3), <c>EAS-00FF1234</c>
    /// <br/>
    /// <br/>Variant 1 uses the base prefix, the first 3 uppercase characters of each
    /// <see cref="GameType"/> enum name (excluding <c>None</c>), so codes shared before variants
    /// were encoded still open as variant 1. Any other playable variant has its own prefix.
    /// </summary>
    public static class GameCode
    {
        private const int DefaultVariant = 1;

        private static readonly Regex CodePattern =
            new(@"\b[A-Za-z0-9]{3}-[0-9A-Fa-f]{8}\b", RegexOptions.Compiled);

        // A variant that changes how the deal plays needs its own prefix, or a friend opening the
        // code would get the same cards under different rules.
        private static readonly Dictionary<(GameType, int), string> VariantPrefixes = new()
        {
            { (GameType.Klondike, 3), "KL3" },
        };

        private static readonly Dictionary<(GameType, int), string> DealToPrefix = new();
        private static readonly Dictionary<string, (GameType, int)> PrefixToDeal =
            new(StringComparer.OrdinalIgnoreCase);

        static GameCode()
        {
            foreach (GameType gt in Enum.GetValues(typeof(GameType)))
            {
                if (gt == GameType.None) continue;
                var name = gt.ToString();
                var prefix = name.Length >= 3
                    ? name.Substring(0, 3).ToUpperInvariant()
                    : name.ToUpperInvariant();

                Register(gt, DefaultVariant, prefix);
            }

            foreach (var ((gameType, variant), prefix) in VariantPrefixes)
                Register(gameType, variant, prefix);
        }

        private static void Register(GameType gameType, int variant, string prefix)
        {
            if (PrefixToDeal.TryGetValue(prefix, out var existing))
                throw new InvalidOperationException(
                    $"GameCode prefix collision: '{prefix}' maps to both {existing} and " +
                    $"({gameType}, {variant}). Use distinct first-3-letter names or another variant prefix.");

            DealToPrefix[(gameType, variant)] = prefix;
            PrefixToDeal[prefix] = (gameType, variant);
        }

        /// <summary>
        /// Encodes a game type, its variant and a seed into a shareable code string.
        /// </summary>
        /// <returns>Code in format "KLO-A3F7B2C1" (12 chars).</returns>
        public static string Encode(GameType gameType, int variant, int seed)
        {
            if (!DealToPrefix.TryGetValue((gameType, variant), out var prefix))
                throw new ArgumentException($"Unsupported game type or variant: {gameType} {variant}",
                    nameof(variant));

            // Convert to unsigned hex to handle negative seeds correctly
            var hex = ((uint)seed).ToString("X8");
            return $"{prefix}-{hex}";
        }

        /// <summary>
        /// Finds the first valid game code inside arbitrary text, such as a whole share post.
        /// </summary>
        /// <returns>The code upper-cased, or null if the text holds none that <see cref="Decode"/> accepts.</returns>
        public static string FindFirst(string text)
        {
            if (string.IsNullOrEmpty(text))
                return null;

            foreach (Match match in CodePattern.Matches(text))
            {
                var candidate = match.Value.ToUpperInvariant();
                if (Decode(candidate) != null)
                    return candidate;
            }

            return null;
        }

        /// <summary>
        /// Decodes a shareable code string back into a game type, variant and seed.
        /// </summary>
        /// <returns>Decoded (GameType, variant, seed) tuple, or null if the code is invalid.</returns>
        public static (GameType gameType, int variant, int seed)? Decode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return null;

            code = code.Trim();
            var dashIndex = code.IndexOf('-');
            if (dashIndex < 1 || dashIndex >= code.Length - 1)
                return null;

            var prefix = code.Substring(0, dashIndex);
            var hexPart = code.Substring(dashIndex + 1);

            if (!PrefixToDeal.TryGetValue(prefix, out var deal))
                return null;

            // Strict format: exactly 8 hex characters (matches Encode output)
            if (hexPart.Length != 8)
                return null;

            if (!uint.TryParse(hexPart, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var unsigned))
                return null;

            return (deal.Item1, deal.Item2, (int)unsigned);
        }
    }
}
