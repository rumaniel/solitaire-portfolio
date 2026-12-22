using System;
using System.Collections.Generic;
using System.Linq;
using Model.Game;

namespace Model.Stats
{
    /// <summary>How one game went, beyond its score: when each face-down tableau card was turned up, and how often the
    /// player undid a move or turned the stock over. Immutable; every change returns a new trace.</summary>
    public sealed class RunTrace : IEquatable<RunTrace>
    {
        /// <summary>The <see cref="RevealMoves"/> value of a card that is still face down.</summary>
        public const int FaceDown = 0;

        /// <summary>Per tableau, per card dealt face down (index 0 is the bottom card): the move number that turned it
        /// up, or <see cref="FaceDown"/>.</summary>
        public IReadOnlyList<IReadOnlyList<int>> RevealMoves { get; }

        public int UndoCount { get; }
        public int StockRecycleCount { get; }

        public RunTrace(IReadOnlyList<IReadOnlyList<int>> revealMoves, int undoCount, int stockRecycleCount)
        {
            if (revealMoves == null) throw new ArgumentNullException(nameof(revealMoves));
            RevealMoves = revealMoves.Select(column => (IReadOnlyList<int>)column.ToArray()).ToArray();
            UndoCount = undoCount;
            StockRecycleCount = stockRecycleCount;
        }

        /// <summary>The trace of a game just dealt: every face-down card still down, nothing counted.</summary>
        public static RunTrace Start(TableState dealt)
        {
            if (dealt == null) throw new ArgumentNullException(nameof(dealt));
            return new RunTrace(dealt.Tableaus.Select(t => (IReadOnlyList<int>)new int[t.FaceUpFromIndex]).ToArray(), 0, 0);
        }

        /// <summary>The trace after the table became <paramref name="table"/> on move <paramref name="moveNumber"/>: a
        /// card newly face up takes that number, and a card an undo turned back down loses its number.</summary>
        public RunTrace Observe(TableState table, int moveNumber)
        {
            if (table == null) throw new ArgumentNullException(nameof(table));
            if (table.Tableaus.Count != RevealMoves.Count)
                throw new ArgumentException("the table is not the one this trace was started on", nameof(table));

            var next = new int[RevealMoves.Count][];
            for (int t = 0; t < RevealMoves.Count; t++)
            {
                int faceDown = Math.Min(table.Tableaus[t].FaceUpFromIndex, RevealMoves[t].Count);
                next[t] = new int[RevealMoves[t].Count];
                for (int i = 0; i < next[t].Length; i++)
                {
                    if (i < faceDown) next[t][i] = FaceDown;
                    else next[t][i] = (RevealMoves[t][i] == FaceDown) ? moveNumber : RevealMoves[t][i];
                }
            }
            return new RunTrace(next, UndoCount, StockRecycleCount);
        }

        public RunTrace WithUndo() => new RunTrace(RevealMoves, UndoCount + 1, StockRecycleCount);

        public RunTrace WithStockRecycle() => new RunTrace(RevealMoves, UndoCount, StockRecycleCount + 1);

        public bool Equals(RunTrace other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            if ((UndoCount != other.UndoCount) || (StockRecycleCount != other.StockRecycleCount)) return false;
            if (RevealMoves.Count != other.RevealMoves.Count) return false;
            for (int t = 0; t < RevealMoves.Count; t++)
                if (!RevealMoves[t].SequenceEqual(other.RevealMoves[t])) return false;
            return true;
        }

        public override bool Equals(object obj) => Equals(obj as RunTrace);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(UndoCount);
            hash.Add(StockRecycleCount);
            foreach (var column in RevealMoves)
            {
                hash.Add(column.Count);
                foreach (int move in column) hash.Add(move);
            }
            return hash.ToHashCode();
        }
    }
}
