using System.Linq;
using Model.Game;
using Model.Stats;
using R3;
using Service.CardService;
using Service.GameService;
using Service.StatsService;

namespace Scene.Ingame
{
    /// <summary>Plays one card game's moves: changes the table, records the move, and only then reports where the move
    /// left the game.</summary>
    public sealed class MoveRunner
    {
        private const int RunLength = 13;

        private readonly IGameService game;
        private readonly ISessionStatsService stats;
        private readonly IScoreRule scoreRule;
        private readonly Subject<TableState> moveSettledSubject = new();

        public MoveRunner(IGameService game, ISessionStatsService stats, IScoreRule scoreRule)
        {
            this.game = game;
            this.stats = stats;
            this.scoreRule = scoreRule;
        }

        /// <summary>Emits the table after each move, once the stats hold that move. Judge a win, an auto-complete or a
        /// dead end here and not on the table change: a win closes the stats, and a move recorded later is lost.</summary>
        public Observable<TableState> OnMoveSettled => moveSettledSubject;

        /// <summary>Plays a card move that <see cref="ICardService.TryMove"/> accepted.</summary>
        public void MoveCards(MoveCardRequest request)
        {
            var before = game.CurrentState;
            game.ExecuteMove(request);
            stats.RecordMove(new ScoredMoveInfo(
                MoveType.CardMove,
                request.SourcePileId.Type,
                request.TargetPileId.Type,
                CausedTableauReveal(before, game.CurrentState, request.SourcePileId)));
            CreditCollectedRuns(before, game.CurrentState);
            moveSettledSubject.OnNext(game.CurrentState);
        }

        /// <summary>Draws from the stock, or turns the waste over when the stock is empty.</summary>
        public void DrawFromStock()
        {
            var before = game.CurrentState;
            game.DrawFromStock();
            stats.RecordMove(new ScoredMoveInfo(
                (before.Stock.Cards.Count == 0) ? MoveType.StockRecycle : MoveType.StockDraw));
            CreditCollectedRuns(before, game.CurrentState);
            moveSettledSubject.OnNext(game.CurrentState);
        }

        public void Undo()
        {
            game.Undo();
            stats.RecordMove(new ScoredMoveInfo(MoveType.Undo));
            moveSettledSubject.OnNext(game.CurrentState);
        }

        /// <summary>Whether taking cards off a pile turned up the face-down card under them.</summary>
        public static bool IsReveal(PileState before, PileState after) =>
            (after.Cards.Count > 0)
            && (after.Cards.Count < before.Cards.Count)
            && !before.IsFaceUp(after.Cards.Count - 1)
            && after.IsFaceUp(after.Cards.Count - 1);

        private static bool CausedTableauReveal(TableState before, TableState after, PileId source)
        {
            if (source.Type != PileType.Tableau) return false;
            var pileBefore = before.Tableaus.FirstOrDefault(p => p.Id.Equals(source));
            var pileAfter = after.Tableaus.FirstOrDefault(p => p.Id.Equals(source));
            return (pileBefore != null) && (pileAfter != null) && IsReveal(pileBefore, pileAfter);
        }

        /// <summary>Scores each run the game collected by itself as one card placed on a foundation. The bonus joins the
        /// move that completed the run, so it adds no move and one undo takes both back.</summary>
        private void CreditCollectedRuns(TableState before, TableState after)
        {
            if (!game.DealRule.AutoCollectCompletedRuns) return;
            int runs = (CardsOnFoundations(after) - CardsOnFoundations(before)) / RunLength;
            int bonus = scoreRule.TableauToFoundation * runs;
            if (bonus != 0) stats.AddScoreToLastMove(bonus);
        }

        private static int CardsOnFoundations(TableState state) => state.Foundations.Sum(f => f.Cards.Count);
    }
}
