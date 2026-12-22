using System.Collections.Generic;
using Model.Game;
using Service.CardService;
using Service.GameService;

namespace Service.HintService
{
    public class HintService : IHintService
    {
        private readonly ICardService cardService;
        private IDealRule dealRule;

        public HintService(ICardService cardService)
        {
            this.cardService = cardService;
        }

        public void Initialize(IDealRule dealRule)
        {
            this.dealRule = dealRule;
        }

        public IReadOnlyList<HintMove> GetHints(TableState state)
        {
            var moves = MoveEnumerator.FindAllMoves(state, cardService, dealRule);
            // Strict total ordering — deterministic across platforms/runs
            moves.Sort((a, b) =>
            {
                int cmp = b.Priority.CompareTo(a.Priority);
                if (cmp != 0) return cmp;
                cmp = ((int)a.MoveType).CompareTo((int)b.MoveType);
                if (cmp != 0) return cmp;
                cmp = ((int)a.Request.SourcePileId.Type).CompareTo((int)b.Request.SourcePileId.Type);
                if (cmp != 0) return cmp;
                cmp = a.Request.SourcePileId.Index.CompareTo(b.Request.SourcePileId.Index);
                if (cmp != 0) return cmp;
                cmp = a.Request.SourceIndex.CompareTo(b.Request.SourceIndex);
                if (cmp != 0) return cmp;
                cmp = ((int)a.Request.TargetPileId.Type).CompareTo((int)b.Request.TargetPileId.Type);
                if (cmp != 0) return cmp;
                return a.Request.TargetPileId.Index.CompareTo(b.Request.TargetPileId.Index);
            });
            return moves;
        }

        public bool HasAnyMove(TableState state)
        {
            return MoveEnumerator.HasAnyMove(state, cardService, dealRule);
        }

        /// <summary>True when every tableau card is face-up and the greedy finish drains the board, stock and waste included.</summary>
        public bool CanAutoComplete(TableState state) => (AutoCompletePlanner.Plan(state, dealRule)?.Count ?? 0) > 0;

        /// <summary>The planned finish, including stock draws; empty when auto-complete is unavailable.</summary>
        public IReadOnlyList<HintMove> GetAutoCompleteMoves(TableState state) =>
            AutoCompletePlanner.Plan(state, dealRule) ?? new List<HintMove>();
    }
}
