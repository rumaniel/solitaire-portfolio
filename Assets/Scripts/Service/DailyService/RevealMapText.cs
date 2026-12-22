using System.Collections.Generic;
using System.Linq;
using Model.Stats;

namespace Service.DailyService
{
    /// <summary>A run's <see cref="RevealGrid"/> as text: one coloured square emoji per card, a line per row.</summary>
    public static class RevealMapText
    {
        private static readonly RevealCell[] Quarters =
            { RevealCell.FirstQuarter, RevealCell.SecondQuarter, RevealCell.ThirdQuarter, RevealCell.LastQuarter };

        private static readonly IReadOnlyDictionary<RevealCell, string> Squares = new Dictionary<RevealCell, string>
        {
            { RevealCell.Blank, "⬛" },
            { RevealCell.StillFaceDown, "⬜" },
            { RevealCell.FirstQuarter, "🟩" },
            { RevealCell.SecondQuarter, "🟨" },
            { RevealCell.ThirdQuarter, "🟧" },
            { RevealCell.LastQuarter, "🟥" },
        };

        public static string Render(RunTrace trace, int totalMoves) =>
            string.Join("\n", RevealGrid.Rows(trace, totalMoves).Select(row => string.Concat(row.Select(cell => Squares[cell]))));

        /// <summary>How many cards were turned up in each quarter, e.g. "🟩 7 · 🟨 13 · 🟧 1 · 🟥 0". Under the map it
        /// says what the colours are and gives two players a number to compare. Every quarter is listed, a zero too,
        /// so the line always reads as the same scale.</summary>
        public static string Tally(RunTrace trace, int totalMoves)
        {
            var cells = RevealGrid.Rows(trace, totalMoves).SelectMany(row => row).ToList();
            return string.Join(" · ", Quarters.Select(quarter => $"{Squares[quarter]} {cells.Count(cell => cell == quarter)}"));
        }
    }
}
