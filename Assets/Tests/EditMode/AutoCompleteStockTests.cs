using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Model.Card;
using Model.Game;
using Service.CardService;
using Service.GameService;
using Service.HintService;

namespace Tests.EditMode
{
    /// <summary>
    /// Auto-complete once every tableau card is face-up but the stock/waste still holds cards.
    /// Plans are replayed through the real game and card services, so the planner's stock model
    /// must match SolitaireGameService.DrawFromStock exactly.
    /// </summary>
    [TestFixture]
    public class AutoCompleteStockTests
    {
        private const int ReplayStepLimit = 500;

        private StubDealRule _rule;
        private SolitaireCardService _cardService;
        private HintService _hintService;
        private SolitaireGameService _gameService;

        private void SetUpRule(StubDealRule rule)
        {
            _rule = rule;
            _cardService = new SolitaireCardService();
            _cardService.Initialize(_rule);
            _hintService = new HintService(_cardService);
            _hintService.Initialize(_rule);
            _gameService = new SolitaireGameService(new ShuffleStrategyProvider());
        }

        [SetUp]
        public void SetUp() => SetUpRule(new StubDealRule { StockDrawCount = 1 });

        [TearDown]
        public void TearDown() => _gameService.Dispose();

        private static PlayingCard C(Rank rank, Suit suit) => new PlayingCard(rank, suit);

        private static PileState Empty(PileType type, int idx = 0) =>
            new PileState(new PileId(type, idx), new List<PlayingCard>(), 0);

        private static PileState FaceUp(PileType type, int idx, params PlayingCard[] cards) =>
            new PileState(new PileId(type, idx), new List<PlayingCard>(cards), 0);

        /// <param name="stock">Bottom to top; the last card is drawn first.</param>
        private static PileState Stock(params PlayingCard[] cards) =>
            new PileState(new PileId(PileType.Stock, 0), new List<PlayingCard>(cards), cards.Length);

        private TableState BuildState(PileState stock = null, PileState waste = null, params PileState[] tableaus)
        {
            var foundations = Enumerable.Range(0, _rule.FoundationCount)
                .Select(i => Empty(PileType.Foundation, i)).ToList();
            var tList = Enumerable.Range(0, _rule.TableauCount)
                .Select(i => i < tableaus.Length ? tableaus[i] : Empty(PileType.Tableau, i)).ToList();
            return new TableState(stock ?? Empty(PileType.Stock), waste ?? Empty(PileType.Waste), foundations, tList);
        }

        /// <summary>Executes one planned move at a time, re-planning from the live state like IngamePresenter does.</summary>
        private void ReplayAutoComplete(TableState start)
        {
            _gameService.Restore(_rule, 0, start, new List<TableState>());

            for (int step = 0; step < ReplayStepLimit; step++)
            {
                var moves = _hintService.GetAutoCompleteMoves(_gameService.CurrentState);
                if (moves.Count == 0) return;

                var move = moves[0];
                if (move.MoveType == HintMoveType.StockDraw)
                {
                    Assert.IsTrue(_gameService.CanDealStock, $"Step {step}: planned a stock draw the game rejects");
                    _gameService.DrawFromStock();
                    continue;
                }

                var validation = _cardService.TryMove(move.Request, _gameService.CurrentState);
                Assert.IsTrue(validation.IsSuccess, $"Step {step}: planned move rejected — {validation.Message}");
                _gameService.ExecuteMove(move.Request);
            }

            Assert.Fail("Auto-complete replay did not terminate");
        }

        private void AssertDrained(TableState state)
        {
            Assert.AreEqual(0, state.Stock.Cards.Count, "Stock not drained");
            Assert.AreEqual(0, state.Waste.Cards.Count, "Waste not drained");
            Assert.IsTrue(state.Tableaus.All(t => t.Cards.Count == 0), "Tableau not drained");
        }

        [Test]
        public void Draw1_AllFaceUp_StockHasCards_AutoCompletesThroughStock()
        {
            var state = BuildState(
                stock: Stock(C(Rank.Three, Suit.Spade), C(Rank.Two, Suit.Spade)),
                waste: null,
                FaceUp(PileType.Tableau, 0, C(Rank.Ace, Suit.Spade)));

            Assert.IsTrue(_hintService.CanAutoComplete(state));
            ReplayAutoComplete(state);
            AssertDrained(_gameService.CurrentState);
        }

        [Test]
        public void Draw1_StartingMidCycle_RecyclesWasteAndAutoCompletes()
        {
            // Waste top is 3♠ (blocked by the missing 2♠ beneath it), stock is empty: needs a recycle.
            var state = BuildState(
                stock: null,
                waste: FaceUp(PileType.Waste, 0, C(Rank.Two, Suit.Spade), C(Rank.Three, Suit.Spade)),
                FaceUp(PileType.Tableau, 0, C(Rank.Ace, Suit.Spade)));

            Assert.IsTrue(_hintService.CanAutoComplete(state));
            ReplayAutoComplete(state);
            AssertDrained(_gameService.CurrentState);
        }

        [Test]
        public void Draw1_MultiSuitStockAndTableau_AutoCompletes()
        {
            var state = BuildState(
                stock: Stock(
                    C(Rank.Two, Suit.Heart), C(Rank.Four, Suit.Spade), C(Rank.Ace, Suit.Heart),
                    C(Rank.Three, Suit.Heart), C(Rank.Two, Suit.Spade)),
                waste: FaceUp(PileType.Waste, 0, C(Rank.Five, Suit.Spade)),
                FaceUp(PileType.Tableau, 0, C(Rank.Four, Suit.Heart), C(Rank.Three, Suit.Spade)),
                FaceUp(PileType.Tableau, 1, C(Rank.Ace, Suit.Spade)));

            Assert.IsTrue(_hintService.CanAutoComplete(state));
            ReplayAutoComplete(state);
            AssertDrained(_gameService.CurrentState);
        }

        [Test]
        public void Draw3_ReachableStockOrder_AutoCompletes()
        {
            SetUpRule(new StubDealRule { StockDrawCount = 3 });

            // First draw-3 lands 4♠, 3♠, 2♠ with 2♠ on top; 5♠ comes on the second draw.
            var state = BuildState(
                stock: Stock(C(Rank.Five, Suit.Spade), C(Rank.Two, Suit.Spade), C(Rank.Three, Suit.Spade), C(Rank.Four, Suit.Spade)),
                waste: null,
                FaceUp(PileType.Tableau, 0, C(Rank.Ace, Suit.Spade)));

            Assert.IsTrue(_hintService.CanAutoComplete(state));
            ReplayAutoComplete(state);
            AssertDrained(_gameService.CurrentState);
        }

        [Test]
        public void Draw3_UnreachableStockOrder_DoesNotAutoComplete()
        {
            SetUpRule(new StubDealRule { StockDrawCount = 3 });

            // After 2♠ plays, 4♠ always lands on top of 3♠ in every draw-3 pass: a true dead end.
            var state = BuildState(
                stock: Stock(C(Rank.Two, Suit.Spade), C(Rank.Four, Suit.Spade), C(Rank.Three, Suit.Spade)),
                waste: null,
                FaceUp(PileType.Tableau, 0, C(Rank.Ace, Suit.Spade)));

            Assert.IsFalse(_hintService.CanAutoComplete(state));
            Assert.AreEqual(0, _hintService.GetAutoCompleteMoves(state).Count);
        }

        [Test]
        public void NoRecycle_StockCardBehindBlockedWaste_DoesNotAutoComplete()
        {
            SetUpRule(new StubDealRule { StockDrawCount = 1, CanRecycleStock = false });

            // 4♠ lands on 3♠ before 2♠ comes out; without a recycle, 3♠ stays buried.
            var state = BuildState(
                stock: Stock(C(Rank.Two, Suit.Spade), C(Rank.Four, Suit.Spade), C(Rank.Three, Suit.Spade)),
                waste: null,
                FaceUp(PileType.Tableau, 0, C(Rank.Ace, Suit.Spade)));

            Assert.IsFalse(_hintService.CanAutoComplete(state));
        }

        [Test]
        public void WasteStockThatDrawsNothing_DoesNotAutoComplete()
        {
            SetUpRule(new StubDealRule { StockDrawCount = 0 });

            var state = BuildState(
                stock: Stock(C(Rank.Two, Suit.Spade)),
                waste: null,
                FaceUp(PileType.Tableau, 0, C(Rank.Ace, Suit.Spade)));

            Assert.IsFalse(_hintService.CanAutoComplete(state));
        }

        [Test]
        public void TableauDealingStock_EmptyStockButOutOfOrderColumn_DoesNotAutoComplete()
        {
            // Easthaven deals land out of order: 3♥ covers A♠ and 2♥ is nowhere, so a finish is impossible.
            // Auto-complete used to start here anyway, play A♥, stall, and keep the stuck panel hidden.
            SetUpRule(new StubDealRule
            {
                HasWaste = false,
                CanRecycleStock = false,
                StockDrawCount = 0,
                StockDealsToTableau = true,
                OnlyKingOnEmptyTableau = false,
            });

            var state = BuildState(
                stock: null,
                waste: null,
                FaceUp(PileType.Tableau, 0, C(Rank.Ace, Suit.Spade), C(Rank.Three, Suit.Heart)),
                FaceUp(PileType.Tableau, 1, C(Rank.Ace, Suit.Heart)));

            Assert.IsFalse(_hintService.CanAutoComplete(state));
        }

        [Test]
        public void TableauDealingStock_WithCardsLeft_DoesNotAutoComplete()
        {
            // Easthaven: a deal buries the face-up columns under unsorted cards, so it stays manual.
            SetUpRule(new StubDealRule
            {
                HasWaste = false,
                CanRecycleStock = false,
                StockDrawCount = 0,
                StockDealsToTableau = true,
                OnlyKingOnEmptyTableau = false,
            });

            var state = BuildState(
                stock: Stock(C(Rank.Two, Suit.Spade)),
                waste: null,
                FaceUp(PileType.Tableau, 0, C(Rank.Ace, Suit.Spade)));

            Assert.IsFalse(_hintService.CanAutoComplete(state));
        }
    }
}
