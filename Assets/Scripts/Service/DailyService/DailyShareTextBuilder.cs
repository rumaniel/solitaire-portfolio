using System;
using Cysharp.Threading.Tasks;
using Model.Stats;
using Service.LocalizationService;
using Shared;

namespace Service.DailyService
{
    /// <summary>The text a player shares for a Daily Challenge they won: the deal's number, the run in four lines, the
    /// reveal map and its colour tally. The Daily panel and the Lobby's results panel both show and copy this.</summary>
    public static class DailyShareTextBuilder
    {
        public const string Table = "Share";
        public const string TemplateKey = "share.daily.template";
        public const string DetailKey = "share.daily.detail";

        public static async UniTask<string> BuildAsync(ILocalizationService localization, DailyRecord record, int streak,
            string playUrl)
        {
            if (localization == null) throw new ArgumentNullException(nameof(localization));
            if (record == null) throw new ArgumentNullException(nameof(record));

            // A day recorded before traces existed has no undo count, deck count or map to show: it gets none of
            // those lines, never a zero.
            string detail = string.Empty;
            if (record.Trace != null)
            {
                var trace = record.Trace.ToTrace();
                detail = await localization.GetStringAsync(Table, DetailKey,
                    trace.UndoCount, DeckPasses(trace),
                    RevealMapText.Render(trace, record.MoveCount) + "\n" + RevealMapText.Tally(trace, record.MoveCount));
            }

            return await localization.GetStringAsync(Table, TemplateKey,
                DailyPuzzle.Number(record.DateKey), TimeFormatHelper.Format(record.ElapsedSeconds), record.MoveCount,
                detail, streak, playUrl ?? string.Empty);
        }

        /// <summary>How many times the player went through the stock: the first pass, and one more per recycle.</summary>
        public static int DeckPasses(RunTrace trace) => trace.StockRecycleCount + 1;
    }
}
