using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using R3;
using Component.Card.Events;
using Data.Card;
using Model.Card;
using Model.Game;
using NaughtyAttributes;
using Service.CardService;

namespace Component.Card
{
    /// <summary>
    /// UI representation of a placeholder with interactive capabilities.
    /// </summary>
    public class UICardsController : MonoBehaviour
    {
        // todo object pooling?
        [SerializeField]
        private UICard cardPrefab;

        private CardSpriteSet currentSpriteSet;

        [SerializeField]
        private RectTransform coverRootTransform;

        // Todo: Create card from pool.
        [SerializeField]
        private List<UICard> activeCards = new List<UICard>();

        [SerializeField]
        private List<UIPlaceHolder> placeholders;

        [SerializeField]
        private CardMoveAnimator moveAnimator;
        public CardMoveAnimator MoveAnimator => moveAnimator;

        private readonly Subject<CardDragStarted> onCardDragStartedSubject = new Subject<CardDragStarted>();
        private readonly Subject<CardDragCanceled> onCardDragCanceledSubject = new Subject<CardDragCanceled>();
        private readonly Subject<CardDroppedOnPile> onCardDroppedOnPileSubject = new Subject<CardDroppedOnPile>();
        private readonly Subject<CardClicked> onCardClickedSubject = new Subject<CardClicked>();
        private readonly Subject<PileId> onPlaceHolderClickedSubject = new Subject<PileId>();
        private readonly Dictionary<UICard, CardBindingInfo> cardBindingMap = new Dictionary<UICard, CardBindingInfo>();

        private CardBindingInfo activeDrag;
        private readonly List<CardBindingInfo> activeDragStack = new List<CardBindingInfo>();
        private readonly List<DropZone> dropZones = new List<DropZone>();
        private readonly Vector3[] cornerBuffer = new Vector3[4];

        public Observable<CardDragStarted> OnCardDragStartedAsObservable() => onCardDragStartedSubject;
        public Observable<CardDragCanceled> OnCardDragCanceledAsObservable() => onCardDragCanceledSubject;
        public Observable<CardDroppedOnPile> OnCardDroppedOnPileAsObservable() => onCardDroppedOnPileSubject;
        public Observable<CardClicked> OnCardClickedAsObservable() => onCardClickedSubject;
        public Observable<PileId> OnPlaceHolderClickedAsObservable() => onPlaceHolderClickedSubject;

        private bool isDropResolved = false;

        private ICardService cardService;

        /// <summary>
        /// Wires the card service so pickup-run validation delegates to the rule source,
        /// not to a hardwired color check. Called by IngamePresenter after DI resolves ICardService.
        /// </summary>
        public void SetCardService(ICardService service) => cardService = service;

        private void Start()
        {
            EnsureCoverIsRaycastTransparent();
            foreach (var placeHolder in placeholders)
            {
                SubscribePlaceHolder(placeHolder);
            }
        }

        /// <summary>The cover hosts the cards being dragged (rendered on top of the table). Drops are
        /// resolved by geometry, not raycasts, but the cover must still stay raycast-transparent so
        /// nothing parked on it can swallow taps or drags meant for the table beneath. Enforced here
        /// (not per-prefab) so any table wired up behaves the same.</summary>
        private void EnsureCoverIsRaycastTransparent()
        {
            if (coverRootTransform == null) return;
            // TryGetComponent, not `?? AddComponent`: GetComponent returns a Unity fake-null when the
            // component is absent, which `??` (reference equality) treats as non-null — so the add
            // would be skipped and the fake-null deref would throw MissingComponentException.
            if (!coverRootTransform.TryGetComponent<CanvasGroup>(out var coverGroup))
                coverGroup = coverRootTransform.gameObject.AddComponent<CanvasGroup>();
            coverGroup.blocksRaycasts = false;
        }

        private void OnDestroy()
        {
            if (placeholders != null)
            {
                foreach (var placeHolder in placeholders)
                {
                    UnsubscribePlaceHolder(placeHolder);
                }
            }

            if (activeCards != null)
            {
                foreach (var card in activeCards)
                {
                    UnsubscribeCard(card);
                }
            }

            foreach (var pair in cardBindingMap)
            {
                pair.Key.OnBeginDragEvent.RemoveAllListeners();
                pair.Key.OnEndDragEvent.RemoveAllListeners();
            }

            cardBindingMap.Clear();
            onCardDragStartedSubject.Dispose();
            onCardDragCanceledSubject.Dispose();
            onCardDroppedOnPileSubject.Dispose();
            onCardClickedSubject.Dispose();
            onPlaceHolderClickedSubject.Dispose();
        }

        private void OnDisable()
        {
            // Scene unload / controller disable: Unity will not deliver further
            // pointer events to this object, so an in-progress drag would be
            // left dangling. Restore any orphaned cards before the controller
            // goes idle.
            AbortLingeringDrag();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // Losing window focus mid-drag (alt-tab, modal dialog, browser tab
            // switch in WebGL) causes Unity to stop sending OnDrag/OnEndDrag,
            // leaving the dragged cards orphaned under coverRoot. Cancel the
            // drag immediately so cards return to their pile.
            if (!hasFocus)
                AbortLingeringDrag();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            // Mobile suspend / OS-level interrupt: same risk as focus loss.
            // Cancel any in-progress drag so the user finds their cards in a
            // sane state when they come back.
            if (pauseStatus)
                AbortLingeringDrag();
        }

        private void SubscribePlaceHolder(UIPlaceHolder placeHolder)
        {
            if (placeHolder == null) return;
            placeHolder.OnClickEvent.RemoveAllListeners();
            placeHolder.OnClickEvent.AddListener((p) => OnPlaceHolderClick(p));
        }

        private void UnsubscribePlaceHolder(UIPlaceHolder placeHolder)
        {
            if (placeHolder == null) return;
            placeHolder.OnClickEvent.RemoveAllListeners();
        }

        [Button("Refresh Cards")]
        private void SubActiveCards()
        {
            if (activeCards != null)
            {
                foreach (var card in activeCards)
                {
                    UnsubscribeCard(card);
                }
            }

            if (activeCards != null)
            {
                foreach (var card in activeCards)
                {
                    SubscribeCard(card, default, default, card.rectTransform.parent);
                }
            }
        }

        public void SubscribeCard(UICard card, PileId sourcePileId, int sourceIndex, Transform parent)
        {
            if (card == null) return;

            cardBindingMap[card] = new CardBindingInfo(card, sourcePileId, sourceIndex, parent);
            card.SetPile(sourcePileId);
            card.OnBeginDragEvent.RemoveAllListeners();
            card.OnEndDragEvent.RemoveAllListeners();
            card.OnPointerClickEvent.RemoveAllListeners();
            card.OnBeginDragEvent.AddListener((c) => OnBeginDrag(c));
            card.OnEndDragEvent.AddListener((c) => OnEndDrag(c));
            card.OnPointerClickEvent.AddListener((c) => OnCardClick(c));
        }


        public void UnsubscribeCard(UICard card)
        {
            if (ReferenceEquals(card, null)) return;
            if (!cardBindingMap.ContainsKey(card)) return;

            if (card != null)
            {
                card.OnBeginDragEvent.RemoveAllListeners();
                card.OnEndDragEvent.RemoveAllListeners();
                card.OnPointerClickEvent.RemoveAllListeners();
            }

            cardBindingMap.Remove(card);
        }

        /// <summary>Sets the active skin and re-skins all currently spawned cards. Newly spawned cards use it too. Forwards to the move animator so ghost overlays use the same skin.</summary>
        public void ApplySpriteSet(CardSpriteSet spriteSet)
        {
            currentSpriteSet = spriteSet;
            if (moveAnimator != null) moveAnimator.ApplySpriteSet(spriteSet);
            if (spriteSet == null) return;
            foreach (var card in activeCards)
            {
                if (card != null) card.SetSpriteSet(spriteSet);
            }
        }

        // Todo: Pooling
        public UICard SpawnCard(PlayingCard card, PileId pileId, int index)
        {
            var placeholder = GetPlaceholder(pileId);
            var anchor = placeholder != null && placeholder.Anchor != null ? placeholder.Anchor : transform;
            var offset = placeholder != null ? placeholder.CardOffset : Vector2.zero;

            var uiCard = Instantiate(cardPrefab, anchor);
            if (currentSpriteSet != null) uiCard.SetSpriteSet(currentSpriteSet);
            uiCard.SetCard(card);
            uiCard.rectTransform.anchoredPosition = offset * index;

            activeCards.Add(uiCard);
            SubscribeCard(uiCard, pileId, index, anchor);
            return uiCard;
        }

        public void DespawnAllCards()
        {
            foreach (var card in activeCards)
            {
                UnsubscribeCard(card);
                if (card != null) Destroy(card.gameObject);
            }
            activeCards.Clear();
            // cardBindingMap must be explicitly cleared here. UnsubscribeCard skips
            // null (destroyed) Unity objects, so any cards destroyed by prior cascade
            // would leave stale entries without this call.
            cardBindingMap.Clear();
        }

        public void DespawnPile(PileId pileId)
        {
            var toRemove = new List<UICard>();
            foreach (var card in activeCards)
                if (cardBindingMap.TryGetValue(card, out var b) && b.SourcePileId.Equals(pileId))
                    toRemove.Add(card);

            foreach (var card in toRemove)
            {
                UnsubscribeCard(card);
                if (card != null) Destroy(card.gameObject);
                activeCards.Remove(card);
            }
        }

        /// <summary>Applies <see cref="CardShadowRule"/> to every spawned card of the pile; call after the pile is laid out.</summary>
        /// <param name="uncoveredTopCount">Top cards laid out apart from the stack (the fanned waste count).</param>
        public void ApplyPileShadows(PileId pileId, int uncoveredTopCount = 1)
        {
            var placeholder = GetPlaceholder(pileId);
            var offset = placeholder != null ? placeholder.CardOffset : Vector2.zero;

            int count = 0;
            foreach (var card in activeCards)
                if (card != null && cardBindingMap.TryGetValue(card, out var b) && b.SourcePileId.Equals(pileId))
                    count++;

            foreach (var card in activeCards)
                if (card != null && cardBindingMap.TryGetValue(card, out var b) && b.SourcePileId.Equals(pileId))
                    card.SetShadowVisible(CardShadowRule.IsVisible(b.SourceIndex, count, offset, uncoveredTopCount));
        }

        public void SetPlaceholderRestoreVisible(PileId pileId, bool visible)
        {
            var placeholder = GetPlaceholder(pileId);
            if (placeholder != null) placeholder.SetRestoreVisible(visible);
        }

        private UIPlaceHolder GetPlaceholder(PileId pileId) =>
            placeholders.FirstOrDefault(p => p.PileId.Type == pileId.Type && p.PileId.Index == pileId.Index);

        /// <summary>
        /// Returns the world position of a card at the given pile and index.
        /// If the card is already spawned, its actual position is used (handles custom
        /// positioning such as waste fan in Draw-3 mode). Otherwise falls back to
        /// placeholder offset calculation.
        /// </summary>
        /// <remarks>
        /// The fallback path uses <c>cardOffset * index</c>, which does not account
        /// for fan positioning. This is acceptable because:
        /// <list type="bullet">
        ///   <item>Move animations call this AFTER render, so target cards are already spawned.</item>
        ///   <item>Stock↔Waste moves skip ghost animation entirely.</item>
        ///   <item>Hint previews use source/target from current state where cards exist.</item>
        /// </list>
        /// If future code paths need fanned positions for not-yet-spawned cards,
        /// the fan offset calculation should be extracted and shared.
        /// </remarks>
        public Vector3 GetCardWorldPosition(PileId pileId, int index)
        {
            var card = FindCard(pileId, index);
            if (card != null)
                return card.rectTransform.position;

            var placeholder = GetPlaceholder(pileId);
            if (placeholder == null || placeholder.Anchor == null) return transform.position;

            var anchor = placeholder.Anchor;
            var localOffset = placeholder.CardOffset * index;
            return anchor.TransformPoint(localOffset);
        }

        /// <summary>
        /// Finds the UICard at the given pile and index. Returns null if not found.
        /// </summary>
        public UICard FindCard(PileId pileId, int index)
        {
            foreach (var card in activeCards)
            {
                if (cardBindingMap.TryGetValue(card, out var b)
                    && b.SourcePileId.Equals(pileId)
                    && b.SourceIndex == index)
                    return card;
            }
            return null;
        }

        /// <summary>The cards on each foundation, bottom first, in pile order.</summary>
        public IReadOnlyList<IReadOnlyList<UICard>> GetFoundationPiles()
        {
            return activeCards
                .Where(card => (card != null) && cardBindingMap.TryGetValue(card, out var b) && (b.SourcePileId.Type == PileType.Foundation))
                .GroupBy(card => cardBindingMap[card].SourcePileId.Index)
                .OrderBy(pile => pile.Key)
                .Select(pile => (IReadOnlyList<UICard>)pile.OrderBy(card => cardBindingMap[card].SourceIndex).ToList())
                .ToList();
        }

        /// <summary>
        /// Highlights the source card(s) and target pile/placeholder for a hint move.
        /// </summary>
        public void ShowHintHighlight(PileId sourcePileId, int sourceIndex, PileId targetPileId)
        {
            ClearHintHighlight();

            // Highlight source card(s) — all cards at sourceIndex and above in the source pile
            foreach (var card in activeCards)
            {
                if (cardBindingMap.TryGetValue(card, out var b)
                    && b.SourcePileId.Equals(sourcePileId)
                    && b.SourceIndex >= sourceIndex)
                {
                    card.SetHighlight(true);
                }
            }

            // Highlight target — either a card on top of target pile, or the placeholder if empty
            UICard topTargetCard = null;
            int topIndex = -1;
            foreach (var card in activeCards)
            {
                if (cardBindingMap.TryGetValue(card, out var b)
                    && b.SourcePileId.Equals(targetPileId)
                    && b.SourceIndex > topIndex)
                {
                    topTargetCard = card;
                    topIndex = b.SourceIndex;
                }
            }

            if (topTargetCard != null)
            {
                topTargetCard.SetHighlight(true);
            }
            else
            {
                var placeholder = GetPlaceholder(targetPileId);
                if (placeholder != null) placeholder.SetHighlight(true);
            }
        }

        /// <summary>
        /// Clears all hint highlights from cards and placeholders.
        /// </summary>
        public void ClearHintHighlight()
        {
            foreach (var card in activeCards)
            {
                if (card != null) card.SetHighlight(false);
            }

            foreach (var placeholder in placeholders)
            {
                if (placeholder != null) placeholder.SetHighlight(false);
            }
        }

        // // Detach one card or a stack from a Pile
        // public List<UICard> DetachFromPile(PileId pileId, int fromIndex)
        // {
        //     var pile = pileCards[pileId];
        //     var detached = pile.GetRange(fromIndex, pile.Count - fromIndex);
        //     pile.RemoveRange(fromIndex, pile.Count - fromIndex);
        //     // Remaining cards in the source pile stay in place — no additional update needed
        //     return detached;
        // }

        // // Attach one card or a stack to the end of a Pile
        // public void AttachToPile(PileId pileId, List<UICard> cards)
        // {
        //     var pile = pileCards[pileId];
        //     var anchor = pileAnchors[pileId];
        //     int startIndex = pile.Count;

        //     foreach (var card in cards)
        //     {
        //         card.rectTransform.SetParent(anchor, false);
        //         card.rectTransform.anchoredPosition = new Vector2(0, -startIndex * cardOffset);
        //         pile.Add(card);
        //         startIndex++;
        //     }
        // }

        #region Event Handlers
        private void OnBeginDrag(UICard card)
        {
            if (card == null) return;
            if (!cardBindingMap.TryGetValue(card, out var binding)) return;
            Debug.Log($"OnBeginDrag: {binding}");

            // Previous drag's OnEndDrag may have been lost — restore orphaned cards.
            AbortLingeringDrag();

            // Gather all cards in the same pile at or above the dragged card's index (stack drag)
            activeDragStack.Clear();
            foreach (var c in activeCards)
            {
                if (cardBindingMap.TryGetValue(c, out var b)
                    && b.SourcePileId.Equals(binding.SourcePileId)
                    && b.SourceIndex >= binding.SourceIndex)
                    activeDragStack.Add(b);
            }
            activeDragStack.Sort((a, b) => a.SourceIndex.CompareTo(b.SourceIndex));

            // Tableau multi-card pickup: the run shape check lives in the card service,
            // not here — that way the rule (Klondike alternating vs Spider same-suit)
            // is a single source of truth. Veto the gesture so EventSystem suppresses
            // OnDrag/OnEndDrag — otherwise the lead card would slide under the pointer
            // while the stack stays put.
            if (binding.SourcePileId.Type == PileType.Tableau
                && activeDragStack.Count > 1
                && !IsValidPickup(activeDragStack))
            {
                activeDragStack.Clear();
                card.RejectDrag();
                return;
            }

            isDropResolved = false;
            activeDrag = binding;

            // Save drag state for all stack cards BEFORE reparenting
            foreach (var b in activeDragStack)
                b.Card.SaveDragStartState();

            // Lead card goes to coverRoot; remaining stack cards become children of the lead
            // so they follow the drag automatically as the lead card moves via OnDrag
            card.rectTransform.SetParent(coverRootTransform, true);
            for (int i = 1; i < activeDragStack.Count; i++)
                activeDragStack[i].Card.rectTransform.SetParent(card.rectTransform, true);

            // Riders are children of the lead, so only the lead scales — the run lifts as one rigid unit.
            for (int i = 0; i < activeDragStack.Count; i++)
                activeDragStack[i].Card.BeginLift(isLead: i == 0, tilt: activeDragStack.Count == 1);

            onCardDragStartedSubject.OnNext(new CardDragStarted(binding.Card, binding.Card.GetCard(), binding.SourcePileId, binding.SourceIndex));
        }

        /// <summary>Delegates the pickup-run check to the card service — the run rule (Klondike
        /// alternating vs Spider same-suit) lives there, never client-side.</summary>
        private bool IsValidPickup(List<CardBindingInfo> stack)
        {
            var run = new List<PlayingCard>(stack.Count);
            foreach (var b in stack)
            {
                var card = b.Card.GetCard();
                if (card == null) return false; // mid-despawn — veto the gesture
                run.Add(card);
            }
            if (cardService == null)
            {
                // A wiring gap (SetCardService never called) would otherwise present as
                // silent dead drags — make it diagnosable.
                Debug.LogWarning("[UICardsController] cardService not wired — multi-card drag vetoed.");
                return false;
            }
            return cardService.IsValidRunPickup(run);
        }

        private void OnEndDrag(UICard card)
        {
            Debug.Log($"OnEndDrag: {card.name}");
            if (activeDrag.Card == null) return;

            // Measured while still lifted so the overlap matches where the player sees the card.
            ResolveDropByOverlap(card);
            EndLift(activeDragStack);

            if (!isDropResolved)
            {
                RevertActiveDrag();
                onCardDragCanceledSubject.OnNext(new CardDragCanceled(activeDrag.Card, activeDrag.Card.GetCard(), activeDrag.SourcePileId, activeDrag.SourceIndex));
            }

            activeDrag = default;
            activeDragStack.Clear();
        }

        /// <summary>Returns the whole dragged run to where it was picked up — riders too, which are
        /// parented to the lead mid-drag and would otherwise stay nested under it.</summary>
        public void RevertActiveDrag()
        {
            EndLift(activeDragStack);
            foreach (var b in activeDragStack)
                if (b.Card != null) b.Card.RestoreToDragStartPosition();
        }

        /// <summary>Snaps every card out of its lift. Must run before any restore/reparent:
        /// SetParent(worldPositionStays: true) would otherwise bake the lift scale into the new parent.</summary>
        private static void EndLift(List<CardBindingInfo> stack)
        {
            foreach (var b in stack)
                if (b.Card != null) b.Card.EndLiftImmediate();
        }

        /// <summary>
        /// Restores orphaned cards from a missed OnEndDrag back to their source pile.
        /// Triggered by new BeginDrag, focus loss, or controller disable.
        /// </summary>
        private void AbortLingeringDrag()
        {
            if (activeDrag.Card == null && activeDragStack.Count == 0) return;

            Debug.LogWarning(
                $"[UICardsController] Lingering drag detected — restoring orphaned cards. " +
                $"Source pile: {activeDrag.SourcePileId} index: {activeDrag.SourceIndex}");

            var canceledBinding = activeDrag;

            EndLift(activeDragStack);
            if (canceledBinding.Card != null) canceledBinding.Card.EndLiftImmediate();

            bool leadRestored = false;

            foreach (var b in activeDragStack)
            {
                if (b.Card == null) continue;
                b.Card.RestoreToDragStartPosition();
                if (b.Card == canceledBinding.Card)
                    leadRestored = true;
            }

            // Fallback restore for the lead card when the stack didn't cover it.
            if (!leadRestored && canceledBinding.Card != null)
                canceledBinding.Card.RestoreToDragStartPosition();

            activeDrag = default;
            activeDragStack.Clear();
            isDropResolved = false;

            if (canceledBinding.Card != null)
            {
                onCardDragCanceledSubject.OnNext(new CardDragCanceled(
                    canceledBinding.Card,
                    canceledBinding.Card.GetCard(),
                    canceledBinding.SourcePileId,
                    canceledBinding.SourceIndex));
            }
        }

        /// <summary>Drops onto every pile the dragged card covers, ranked by overlap; the presenter
        /// takes the first one the rules accept. A single point (pointer or card center) missed
        /// whenever the card was grabbed off-center or released in a column gap.</summary>
        private void ResolveDropByOverlap(UICard card)
        {
            var camera = Camera.main;
            if (camera == null) return;

            var candidates = DropTargetRanking.Rank(ScreenBounds(card.rectTransform, camera), activeDrag.SourcePileId, CollectDropZones(camera));
            if (candidates.Count == 0) return;

            isDropResolved = true;
            Debug.Log($"Drop candidates: {string.Join(", ", candidates)}");
            onCardDroppedOnPileSubject.OnNext(new CardDroppedOnPile(
                activeDrag.Card,
                activeDrag.Card.GetCard(),
                activeDrag.SourcePileId,
                activeDrag.SourceIndex,
                candidates,
                activeDragStack.Count));
        }

        /// <summary>Each pile's zone spans its placeholder and every card laid on it, so a tableau
        /// column counts from its base down to its last card.</summary>
        private List<DropZone> CollectDropZones(Camera camera)
        {
            dropZones.Clear();
            foreach (var placeHolder in placeholders)
            {
                if ((placeHolder == null) || !placeHolder.isActiveAndEnabled) continue;
                var bounds = ScreenBounds((RectTransform)placeHolder.transform, camera);
                foreach (var card in activeCards)
                {
                    if ((card == null) || !cardBindingMap.TryGetValue(card, out var binding)) continue;
                    if (!binding.SourcePileId.Equals(placeHolder.PileId)) continue;
                    bounds = Encapsulate(bounds, ScreenBounds(card.rectTransform, camera));
                }
                dropZones.Add(new DropZone(placeHolder.PileId, bounds));
            }
            return dropZones;
        }

        private Rect ScreenBounds(RectTransform rectTransform, Camera camera)
        {
            rectTransform.GetWorldCorners(cornerBuffer);
            var min = RectTransformUtility.WorldToScreenPoint(camera, cornerBuffer[0]);
            var max = min;
            for (int i = 1; i < cornerBuffer.Length; i++)
            {
                var point = RectTransformUtility.WorldToScreenPoint(camera, cornerBuffer[i]);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Rect Encapsulate(Rect a, Rect b) =>
            Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        private void OnCardClick(UICard card)
        {
            if (card == null) return;
            if (!cardBindingMap.TryGetValue(card, out var binding)) return;
            onCardClickedSubject.OnNext(new CardClicked(binding.Card, binding.Card.GetCard(), binding.SourcePileId, binding.SourceIndex));
        }

        private void OnPlaceHolderClick(UIPlaceHolder placeHolder)
        {
            if (placeHolder == null) return;
            onPlaceHolderClickedSubject.OnNext(placeHolder.PileId);
        }
        #endregion

        private readonly struct CardBindingInfo
        {
            public UICard Card { get; }
            public PileId SourcePileId { get; }
            public int SourceIndex { get; }
            public Transform SourceTransform { get; }

            public CardBindingInfo(UICard card, PileId sourcePileId, int sourceIndex, Transform sourceTransform)
            {
                Card = card;
                SourcePileId = sourcePileId;
                SourceIndex = sourceIndex;
                SourceTransform = sourceTransform;
            }

            public override string ToString()
            {
                return $"CardBindingInfo(Card: {Card.name}, SourcePileId: {SourcePileId}, SourceIndex: {SourceIndex})";
            }
        }
    }
}
