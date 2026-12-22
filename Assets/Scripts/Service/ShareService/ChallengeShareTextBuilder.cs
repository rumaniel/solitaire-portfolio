using System;
using Cysharp.Threading.Tasks;
using Model.Game;
using Service.LocalizationService;
using Shared;

namespace Service.ShareService
{
    /// <summary>The text a player shares after winning a normal game: the game, the run, a link and the game code.</summary>
    public static class ChallengeShareTextBuilder
    {
        public const string Table = "Share";
        public const string TemplateKey = "share.challenge.template";
        public const string UndoKey = "share.challenge.undo";

        /// <summary>The table that holds the game names of <see cref="GameNameKey"/>.</summary>
        public const string UiTable = "UI";

        /// <summary>The play link that opens the deal of <paramref name="code"/>; <paramref name="baseUrl"/> ends with "/".</summary>
        public static string Link(string baseUrl, string code) => baseUrl + "?c=" + code;

        /// <summary>A game can be challenged only when its deal came from a seed.</summary>
        public static bool CanShare(int? seed) => seed.HasValue;

        /// <summary>The Lobby string key naming a game; only Klondike has a variant (its draw count) that changes the name.</summary>
        public static string GameNameKey(GameType type, int variant)
        {
            switch (type)
            {
                case GameType.Klondike: return variant == 3 ? "lobby.game.klondike_3" : "lobby.game.klondike_1";
                case GameType.Easthaven: return "lobby.game.easthaven";
                case GameType.Spider: return "lobby.game.spider";
                case GameType.Pyramid: return "lobby.game.pyramid";
                case GameType.TriPeaks: return "lobby.game.tripeaks";
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }

        /// <param name="undoCount">Null for a game without undo; its segment is then left out.</param>
        public static async UniTask<string> BuildAsync(ILocalizationService localization, GameType type, int variant,
            float elapsedSeconds, int moves, int? undoCount, string code, string baseUrl)
        {
            if (localization == null) throw new ArgumentNullException(nameof(localization));

            // The Lobby tile strings break the line between the game and its variant; the header is one line.
            var gameName = (await localization.GetStringAsync(UiTable, GameNameKey(type, variant))).Replace('\n', ' ');
            var undo = undoCount.HasValue
                ? await localization.GetStringAsync(Table, UndoKey, undoCount.Value)
                : string.Empty;

            return await localization.GetStringAsync(Table, TemplateKey,
                gameName, TimeFormatHelper.Format(elapsedSeconds), moves, undo, Link(baseUrl, code), code);
        }
    }
}
