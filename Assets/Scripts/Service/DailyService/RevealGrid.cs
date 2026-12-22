using System;
using System.Collections.Generic;
using System.Linq;
using Model.Stats;

namespace Service.DailyService
{
    /// <summary>What one square of a reveal map shows.</summary>
    public enum RevealCell
    {
        /// <summary>No card was dealt face down here: the column is shorter than this row.</summary>
        Blank,
        StillFaceDown,
        FirstQuarter,
        SecondQuarter,
        ThirdQuarter,
        LastQuarter,
    }

    /// <summary>Lays a run's reveals out as the staircase the face-down cards were dealt in, each card marked with the
    /// quarter of the game in which it was turned up. The share text and the Daily panel both draw this.</summary>
    public static class RevealGrid
    {
        /// <summary>One list per row, top row first as on the table. Tableaus dealt no face-down card have no column.</summary>
        public static IReadOnlyList<IReadOnlyList<RevealCell>> Rows(RunTrace trace, int totalMoves)
        {
            if (trace == null) throw new ArgumentNullException(nameof(trace));
            if (totalMoves <= 0) throw new ArgumentOutOfRangeException(nameof(totalMoves));

            var columns = trace.RevealMoves.Where(column => column.Count > 0).ToList();
            int rowCount = columns.Count == 0 ? 0 : columns.Max(column => column.Count);
            var rows = new List<IReadOnlyList<RevealCell>>(rowCount);
            for (int row = 0; row < rowCount; row++)
                rows.Add(columns.Select(column => row < column.Count ? Cell(column[row], totalMoves) : RevealCell.Blank).ToArray());
            return rows;
        }

        private static RevealCell Cell(int move, int totalMoves)
        {
            if (move == RunTrace.FaceDown) return RevealCell.StillFaceDown;
            // Wins saved before the winning move was counted can hold a reveal numbered one past the count; it belongs
            // to the last quarter.
            int quarter = Math.Min(3, (move - 1) * 4 / totalMoves);
            return RevealCell.FirstQuarter + quarter;
        }
    }
}
