using System;
using System.Collections.Generic;
using System.Linq;
using Model.Card;
using Model.Game;
using Model.Stats;
using NUnit.Framework;
using R3;
using Scene.Ingame;
using Service.CardService;
using Service.GameService;
using Service.HintService;
using Service.StatsService;

namespace Tests.EditMode
{
    /// <summary>Plays real moves through the real game and stats services, and reacts to a settled move the way
    /// IngamePresenter does: a win closes the stats, and a finishable table starts the auto-complete at once.</summary>
    [TestFixture]
    public class MoveRunnerTests
    {
        private SolitaireGameService game;
        private SessionStatsService stats;
        private StubScoreRule scoreRule;
        private HintService hints;
        private MoveRunner runner;
        private CompositeDisposable subscriptions;
        private List<SessionStats> settled;
        private SessionStats savedWin;

        [SetUp]
        public void SetUp()
        {
            game = new SolitaireGameService(new ShuffleStrategyProvider());
            stats = new SessionStatsService();
            scoreRule = new StubScoreRule();
            subscriptions = new CompositeDisposable();
            settled = new List<SessionStats>();
            savedWin = null;
        }

        [TearDown]
        public void TearDown()
        {
            subscriptions.Dispose();
            game.Dispose();
            stats.Dispose();
        }

        private void StartGame(StubDealRule rule, TableState table)
        {
            var cards = new SolitaireCardService();
            cards.Initialize(rule);
            hints = new HintService(cards);
            hints.Initialize(rule);
            game.Restore(rule, 1, table, new List<TableState>());
            stats.Initialize(scoreRule);
            stats.BeginTrace(table);
            runner = new MoveRunner(game, stats, scoreRule);
            game.OnTableStateChanged.Subscribe(stats.ObserveTable).AddTo(subscriptions);
            runner.OnMoveSettled.Subscribe(OnMoveSettled).AddTo(subscriptions);
        }

        private void OnMoveSettled(TableState table)
        {
            settled.Add(stats.Current.Snapshot());
            if (game.IsWon(table) && !stats.Current.IsFinished)
            {
                stats.MarkWon();
                savedWin = stats.Current.Snapshot();
            }
            else if (hints.CanAutoComplete(table))
            {
                runner.MoveCards(hints.GetAutoCompleteMoves(table)[0].Request);
            }
        }

        private static PileId Tableau(int index) => new PileId(PileType.Tableau, index);

        private static PileId Foundation(int index) => new PileId(PileType.Foundation, index);

        private static PlayingCard Card(Suit suit, Rank rank) => new PlayingCard(rank, suit);

        /// <summary>The cards of <paramref name="suit"/> from one rank to another, both included.</summary>
        private static PlayingCard[] Cards(Suit suit, Rank first, Rank last)
        {
            int step = (first <= last) ? 1 : -1;
            return Enumerable.Range(0, Math.Abs((int)last - (int)first) + 1)
                .Select(i => Card(suit, (Rank)((int)first + (i * step)))).ToArray();
        }

        private static PileState Pile(PileId id, int faceDown, params PlayingCard[] cards) =>
            new PileState(id, cards.ToList(), faceDown);

        private static TableState Table(StubDealRule rule, PlayingCard[][] foundations, PileState[] tableaus,
            params PlayingCard[] stock) => new TableState(
                Pile(new PileId(PileType.Stock, 0), stock.Length, stock),
                Pile(new PileId(PileType.Waste, 0), 0),
                Enumerable.Range(0, rule.FoundationCount)
                    .Select(i => Pile(Foundation(i), 0, (i < foundations.Length) ? foundations[i] : new PlayingCard[0])).ToList(),
                Enumerable.Range(0, rule.TableauCount)
                    .Select(i => (i < tableaus.Length) ? tableaus[i] : Pile(Tableau(i), 0)).ToList());

        /// <summary>Three finished suits, and the hearts up to <paramref name="topHeart"/>.</summary>
        private static PlayingCard[][] FoundationsWithHeartsUpTo(Rank topHeart) => new[]
        {
            Cards(Suit.Spade, Rank.Ace, Rank.King),
            Cards(Suit.Club, Rank.Ace, Rank.King),
            Cards(Suit.Diamond, Rank.Ace, Rank.King),
            Cards(Suit.Heart, Rank.Ace, topHeart),
        };

        private static StubDealRule SpiderRule() => new StubDealRule
        {
            TableauCount = 3,
            FoundationCount = 2,
            HasWaste = false,
            CanRecycleStock = false,
            StockDealsToTableau = true,
            OnlyKingOnEmptyTableau = false,
            RunRuleOverride = TableauRunRule.SameSuit,
            DropRuleOverride = TableauDropRule.AnySuit,
            AutoCollectCompletedRunsOverride = true,
        };

        [Test]
        public void TheWinningMove_IsInTheStatsTheWinSaves()
        {
            var rule = new StubDealRule();
            StartGame(rule, Table(rule, FoundationsWithHeartsUpTo(Rank.Queen),
                new[] { Pile(Tableau(0), 0, Card(Suit.Heart, Rank.King)) }));

            runner.MoveCards(new MoveCardRequest(Card(Suit.Heart, Rank.King), Tableau(0), 0, Foundation(3), 1));

            Assert.IsNotNull(savedWin, "the move did not win");
            Assert.AreEqual(1, savedWin.MoveCount);
            Assert.AreEqual(scoreRule.TableauToFoundation, savedWin.Score);
            Assert.AreEqual(savedWin.MoveCount, stats.Current.MoveCount, "the panel reads another count than the save");
            Assert.AreEqual(savedWin.Score, stats.Current.Score, "the panel reads another score than the save");
        }

        [Test]
        public void SpidersLastRun_IsInTheStatsTheWinSaves()
        {
            var rule = SpiderRule();
            StartGame(rule, Table(rule, new[] { Cards(Suit.Spade, Rank.King, Rank.Ace) }, new[]
            {
                Pile(Tableau(0), 0, Cards(Suit.Spade, Rank.King, Rank.Two)),
                Pile(Tableau(1), 0, Card(Suit.Spade, Rank.Ace)),
            }));

            runner.MoveCards(new MoveCardRequest(Card(Suit.Spade, Rank.Ace), Tableau(1), 0, Tableau(0), 1));

            Assert.IsNotNull(savedWin, "the move did not win");
            Assert.AreEqual(1, savedWin.MoveCount);
            Assert.AreEqual(scoreRule.TableauToFoundation, savedWin.Score);
        }

        [Test]
        public void AWinThatAutoCompletesFromTheLastReveal_CountsBothMoves()
        {
            var rule = new StubDealRule();
            StartGame(rule, Table(rule, FoundationsWithHeartsUpTo(Rank.Jack),
                new[] { Pile(Tableau(0), 1, Card(Suit.Heart, Rank.King), Card(Suit.Heart, Rank.Queen)) }));

            runner.MoveCards(new MoveCardRequest(Card(Suit.Heart, Rank.Queen), Tableau(0), 1, Foundation(3), 1));

            Assert.IsNotNull(savedWin, "the moves did not win");
            Assert.AreEqual(2, savedWin.MoveCount);
            Assert.AreEqual((2 * scoreRule.TableauToFoundation) + scoreRule.TableauReveal, savedWin.Score);
            Assert.AreEqual(1, savedWin.Trace.RevealMoves[0][0], "the first of the two moves turned the king up");
        }

        [Test]
        public void StockMovesAndUndo_AreRecordedBeforeTheyAreJudged()
        {
            var rule = new StubDealRule();
            StartGame(rule, Table(rule, new PlayingCard[0][],
                new[] { Pile(Tableau(0), 1, Card(Suit.Club, Rank.Nine), Card(Suit.Heart, Rank.Two)) },
                Card(Suit.Spade, Rank.Five)));

            runner.DrawFromStock();
            runner.DrawFromStock();
            runner.Undo();

            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, settled.Select(s => s.MoveCount).ToArray());
            CollectionAssert.AreEqual(new[] { 0, 1, 1 }, settled.Select(s => s.Trace.StockRecycleCount).ToArray());
            CollectionAssert.AreEqual(new[] { false, false, true }, settled.Select(s => s.UndoUsed).ToArray());
        }

        [Test]
        public void UndoingACollectedRun_TakesItsBonusBack()
        {
            var rule = SpiderRule();
            StartGame(rule, Table(rule, new PlayingCard[0][], new[]
            {
                Pile(Tableau(0), 0, Cards(Suit.Spade, Rank.King, Rank.Two)),
                Pile(Tableau(1), 0, Card(Suit.Spade, Rank.Ace)),
                Pile(Tableau(2), 0, Card(Suit.Spade, Rank.Nine)),
            }));

            runner.MoveCards(new MoveCardRequest(Card(Suit.Spade, Rank.Ace), Tableau(1), 0, Tableau(0), 1));
            Assert.AreEqual(scoreRule.TableauToFoundation, stats.Current.Score);

            runner.Undo();
            Assert.AreEqual(0, stats.Current.Score);
            Assert.AreEqual(2, stats.Current.MoveCount);
        }
    }
}
