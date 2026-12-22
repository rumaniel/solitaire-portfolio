using System.Collections.Generic;
using System.Linq;
using MemoryPack;
using Model.Game;
using Model.Stats;
using NUnit.Framework;
using Service.DailyService;
using Service.GameService;
using Service.StatsService;

namespace Tests.EditMode
{
    [MemoryPackable]
    public partial class DailyRecordBeforeTraces
    {
        public string DateKey;
        public bool Won;
        public int Score;
        public int MoveCount;
        public float ElapsedSeconds;
    }

    [MemoryPackable]
    public partial class DailyStatsBeforeTraces
    {
        public int CurrentStreak;
        public int BestStreak;
        public int TotalCompleted;
        public int TotalAttempted;
        public string LastCompletedDateKey;
        public List<DailyRecordBeforeTraces> History;
    }

    [MemoryPackable]
    public partial class SessionStatsDtoBeforeTraces
    {
        public int Score { get; set; }
        public int MoveCount { get; set; }
        public float ElapsedSeconds { get; set; }
        public bool UndoUsed { get; set; }
        public bool HintUsed { get; set; }
        public int HintCount { get; set; }
    }

    [TestFixture]
    public class RunTraceTests
    {
        private static TableState Deal() =>
            DealBuilder.Build(DeckFactory.CreateShuffled(12345), DailySeedResolverV2.FrozenKlondikeDrawOneRuleInstance);

        /// <summary>The dealt table with tableau <paramref name="index"/> showing only <paramref name="faceDown"/> cards down.</summary>
        private static TableState WithFaceDown(TableState table, int index, int faceDown)
        {
            var tableaus = table.Tableaus.ToList();
            tableaus[index] = new PileState(tableaus[index].Id, tableaus[index].Cards.ToList(), faceDown);
            return new TableState(table.Stock, table.Waste, table.Foundations.ToList(), tableaus, table.WasteFanCount);
        }

        [Test]
        public void Start_HasOneFaceDownEntryPerHiddenCard()
        {
            var trace = RunTrace.Start(Deal());

            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6 }, trace.RevealMoves.Select(c => c.Count).ToArray());
            Assert.IsTrue(trace.RevealMoves.All(c => c.All(move => move == RunTrace.FaceDown)));
            Assert.AreEqual(0, trace.UndoCount);
            Assert.AreEqual(0, trace.StockRecycleCount);
        }

        [Test]
        public void Observe_NumbersACardTurnedUp_AndKeepsItsNumberLater()
        {
            var dealt = Deal();
            var trace = RunTrace.Start(dealt)
                .Observe(WithFaceDown(dealt, 6, 5), 4)
                .Observe(WithFaceDown(WithFaceDown(dealt, 6, 5), 3, 2), 9);

            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0, 4 }, trace.RevealMoves[6].ToArray());
            CollectionAssert.AreEqual(new[] { 0, 0, 9 }, trace.RevealMoves[3].ToArray());
        }

        [Test]
        public void Observe_AnUndoThatTurnsACardBackDown_ClearsItsNumber()
        {
            var dealt = Deal();
            var trace = RunTrace.Start(dealt).Observe(WithFaceDown(dealt, 6, 5), 4).Observe(dealt, 5);

            Assert.IsTrue(trace.RevealMoves[6].All(move => move == RunTrace.FaceDown));
        }

        [Test]
        public void Observe_DoesNotChangeTheTraceItWasCalledOn()
        {
            var dealt = Deal();
            var start = RunTrace.Start(dealt);

            start.Observe(WithFaceDown(dealt, 6, 5), 4);

            Assert.AreEqual(RunTrace.Start(dealt), start);
        }

        [Test]
        public void Equality_ComparesRevealsAndCounts()
        {
            var dealt = Deal();

            Assert.AreEqual(RunTrace.Start(dealt).WithUndo(), RunTrace.Start(dealt).WithUndo());
            Assert.AreEqual(RunTrace.Start(dealt).WithUndo().GetHashCode(), RunTrace.Start(dealt).WithUndo().GetHashCode());
            Assert.AreNotEqual(RunTrace.Start(dealt), RunTrace.Start(dealt).WithUndo());
            Assert.AreNotEqual(RunTrace.Start(dealt), RunTrace.Start(dealt).WithStockRecycle());
            Assert.AreNotEqual(RunTrace.Start(dealt), RunTrace.Start(dealt).Observe(WithFaceDown(dealt, 6, 5), 4));
        }

        [Test]
        public void Dto_RoundTripsThroughMemoryPack()
        {
            var dealt = Deal();
            var trace = RunTrace.Start(dealt).Observe(WithFaceDown(dealt, 6, 3), 7).WithUndo().WithStockRecycle().WithStockRecycle();

            var back = MemoryPackSerializer.Deserialize<RunTraceDto>(MemoryPackSerializer.Serialize(RunTraceDto.From(trace)));

            Assert.AreEqual(trace, back.ToTrace());
        }

        // --- saves written before traces existed ---

        [Test]
        public void DailyStats_SavedBeforeTraces_LoadsWithNoTrace()
        {
            var old = new DailyStatsBeforeTraces
            {
                CurrentStreak = 2, BestStreak = 5, TotalCompleted = 9, TotalAttempted = 11, LastCompletedDateKey = "2026-11-27",
                History = new List<DailyRecordBeforeTraces>
                {
                    new DailyRecordBeforeTraces { DateKey = "2026-11-26", Won = true, Score = 470, MoveCount = 234, ElapsedSeconds = 564f },
                    new DailyRecordBeforeTraces { DateKey = "2026-11-27", Won = true, Score = 500, MoveCount = 161, ElapsedSeconds = 418f },
                },
            };

            var loaded = MemoryPackSerializer.Deserialize<DailyStats>(MemoryPackSerializer.Serialize(old));

            Assert.AreEqual(2, loaded.CurrentStreak);
            Assert.AreEqual("2026-11-27", loaded.LastCompletedDateKey);
            Assert.AreEqual(2, loaded.History.Count);
            Assert.AreEqual(161, loaded.History[1].MoveCount);
            Assert.AreEqual(418f, loaded.History[1].ElapsedSeconds);
            Assert.IsNull(loaded.History[0].Trace);
            Assert.IsNull(loaded.History[1].Trace);
        }

        [Test]
        public void SessionStats_SavedBeforeTraces_LoadsWithNoTrace()
        {
            var old = new SessionStatsDtoBeforeTraces { Score = 120, MoveCount = 40, ElapsedSeconds = 95f, UndoUsed = true, HintCount = 2 };

            var loaded = MemoryPackSerializer.Deserialize<SessionStatsDto>(MemoryPackSerializer.Serialize(old));
            var stats = GameSnapshotConverter.ToSessionStats(loaded);

            Assert.AreEqual(40, stats.MoveCount);
            Assert.IsTrue(stats.UndoUsed);
            Assert.AreEqual(2, stats.HintCount);
            Assert.IsNull(stats.Trace);
        }

        // --- recording ---

        [Test]
        public void Service_CountsUndosAndStockRecycles_AndNumbersReveals()
        {
            var dealt = Deal();
            using var service = new SessionStatsService();
            service.Initialize(new StubScoreRule());
            service.BeginTrace(dealt);

            service.ObserveTable(WithFaceDown(dealt, 6, 5));
            service.RecordMove(new ScoredMoveInfo(MoveType.CardMove));
            service.RecordMove(new ScoredMoveInfo(MoveType.StockRecycle));
            service.ObserveTable(dealt);
            service.RecordMove(new ScoredMoveInfo(MoveType.Undo));
            service.ObserveTable(WithFaceDown(dealt, 6, 5));
            service.RecordMove(new ScoredMoveInfo(MoveType.CardMove));

            var trace = service.Current.Trace;
            Assert.AreEqual(1, trace.UndoCount);
            Assert.AreEqual(1, trace.StockRecycleCount);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0, 4 }, trace.RevealMoves[6].ToArray());
        }

        [Test]
        public void Service_ARestoredGameWithNoTrace_StaysWithout()
        {
            var dealt = Deal();
            using var service = new SessionStatsService();
            service.Restore(new StubScoreRule(), new SessionStats { MoveCount = 40, UndoUsed = true });

            service.ObserveTable(WithFaceDown(dealt, 6, 5));
            service.RecordMove(new ScoredMoveInfo(MoveType.Undo));

            Assert.IsNull(service.Current.Trace);
        }

        // --- the map ---

        [Test]
        public void Map_DrawsTheStaircase_ColouredByQuarterOfTheGame()
        {
            // Tableau 0 has no face-down card and no column. 100 moves: 1-25 green, 26-50 yellow, 51-75 orange, 76+ red.
            var trace = new RunTrace(new IReadOnlyList<int>[]
            {
                new int[0],
                new[] { 10 },
                new[] { 30, 20 },
                new[] { 40, 30, 5 },
                new[] { 45, 40, 26, 25 },
                new[] { 60, 50, 51, 12, 3 },
                new[] { 101, 76, 75, 70, 33, 1 },
            }, 0, 0);

            var map = RevealMapText.Render(trace, 100);

            Assert.AreEqual(
                "🟩🟨🟨🟨🟧🟥\n" +
                "⬛🟩🟨🟨🟨🟥\n" +
                "⬛⬛🟩🟨🟧🟧\n" +
                "⬛⬛⬛🟩🟩🟧\n" +
                "⬛⬛⬛⬛🟩🟨\n" +
                "⬛⬛⬛⬛⬛🟩", map);
        }

        [Test]
        public void PuzzleNumber_CountsDaysFromTheFirstDay()
        {
            Assert.AreEqual(1, DailyPuzzle.Number(DailySeed.DateKey(DailyPuzzle.FirstDay)));
            Assert.AreEqual(2, DailyPuzzle.Number(DailySeed.DateKey(DailyPuzzle.FirstDay.AddDays(1))));
            Assert.AreEqual(366, DailyPuzzle.Number(DailySeed.DateKey(DailyPuzzle.FirstDay.AddDays(365))));
        }
    }
}
