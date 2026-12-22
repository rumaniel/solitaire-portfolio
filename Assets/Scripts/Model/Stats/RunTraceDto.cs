using System.Linq;
using MemoryPack;

namespace Model.Stats
{
    /// <summary>Saved form of a <see cref="RunTrace"/>. A save written before traces existed reads back as null.</summary>
    [MemoryPackable]
    public partial class RunTraceDto
    {
        /// <summary>How many cards each tableau was dealt face down.</summary>
        public int[] FaceDownCounts { get; set; }

        /// <summary>Every tableau's reveal moves, one tableau after another.</summary>
        public int[] RevealMoves { get; set; }

        public int UndoCount { get; set; }
        public int StockRecycleCount { get; set; }

        public static RunTraceDto From(RunTrace trace)
        {
            if (trace == null) return null;
            return new RunTraceDto
            {
                FaceDownCounts = trace.RevealMoves.Select(column => column.Count).ToArray(),
                RevealMoves = trace.RevealMoves.SelectMany(column => column).ToArray(),
                UndoCount = trace.UndoCount,
                StockRecycleCount = trace.StockRecycleCount,
            };
        }

        public RunTrace ToTrace()
        {
            var columns = new int[FaceDownCounts.Length][];
            int at = 0;
            for (int t = 0; t < columns.Length; t++)
            {
                columns[t] = RevealMoves.Skip(at).Take(FaceDownCounts[t]).ToArray();
                at += FaceDownCounts[t];
            }
            return new RunTrace(columns, UndoCount, StockRecycleCount);
        }
    }
}
