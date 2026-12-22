using System;
using System.Collections.Generic;
using System.Threading;
using Component.Card;
using Cysharp.Threading.Tasks;
using Data.Card;
using Model.Game;
using NaughtyAttributes;
using R3;
using UnityEngine;
using UnityEngine.UI;

namespace Component.Celebration
{
    /// <summary>
    /// Plays one win show over the table, holds its last picture until the result panel is ready, then fades away
    /// behind that panel. It draws above the table and below the panels, and is switched off between wins.
    /// </summary>
    public sealed class WinCelebrationStage : MonoBehaviour
    {
        private enum Phase
        {
            Down,
            Playing,
            Holding,
            Lifting
        }

        /// <summary>Quick taps that were still playing the last moves must not skip the show.</summary>
        private const float SkipGuardSeconds = 0.4f;

        private const float ScrimSeconds = 0.4f;
        private const float LiftSeconds = 0.35f;
        private const float LiftedEmblemGrowth = 0.25f;
        private const int ForcedSeed = 1;

        /// <summary>A slow frame holds the show up for a moment instead of skipping a part of it.</summary>
        private const float LongestStep = 0.1f;

        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image scrim;
        [SerializeField] private SparkGraphic lightBehind;
        [SerializeField] private RectTransform cardRoot;
        [SerializeField] private SparkGraphic lightInFront;
        [SerializeField] private EmblemView emblem;
        [SerializeField] private FlyerCardView cardPrefab;

        [Tooltip("The faces until a skin is applied, like a table card's own.")]
        [SerializeField] private CardSpriteSet spriteSet;

        [Tooltip("None plays the shows in turn. Any other plays every win with that show and the same random values, so captures repeat exactly.")]
        [SerializeField] private WinShowKind forcedShow;

        private readonly Subject<string> soundSubject = new();
        private readonly List<FlyerCardView> cards = new();
        private readonly bool[] raised = new bool[FlyerDeck.Count];
        private readonly List<Spark> sparksBehind = new();
        private readonly List<Spark> sparksInFront = new();

        private IReadOnlyList<UICard> realCards = Array.Empty<UICard>();
        private IWinShow show;
        private Phase phase = Phase.Down;
        private float time;
        private float liftTime;
        private int nextSound;
        private bool emblemHandedOver;
        private UniTaskCompletionSource pending;
        private CancellationTokenRegistration cancellation;

        /// <summary>Keys of the sounds the show makes, as they are due.</summary>
        public Observable<string> OnSound => soundSubject;

        /// <summary>The emblem the show ended on, or null when it has none or the stage is down.</summary>
        public RectTransform HeldEmblem
            => ((phase == Phase.Holding) && show.EmblemAt(time).IsVisible) ? emblem.RectTransform : null;

        /// <summary>The faces the show's cards get from the next show on.</summary>
        public void ApplySpriteSet(CardSpriteSet next) => spriteSet = next;

        /// <summary>
        /// Plays a show. Completes when it is over or skipped, leaving its last picture up until <see cref="LiftAsync"/>
        /// or <see cref="Clear"/>; a cancel or an error takes the stage down at once.
        /// </summary>
        /// <param name="foundationPiles">The finished foundations, bottom cards first; empty for a board game, whose show brings its own deck.</param>
        public UniTask PlayAsync(WinShowKind kind, IReadOnlyList<IReadOnlyList<UICard>> foundationPiles, CancellationToken ct)
        {
            return (forcedShow == WinShowKind.None)
                ? PlayAsync(kind, foundationPiles, UnityEngine.Random.Range(0, int.MaxValue), ct)
                : PlayAsync(forcedShow, foundationPiles, ForcedSeed, ct);
        }

        private UniTask PlayAsync(WinShowKind kind, IReadOnlyList<IReadOnlyList<UICard>> foundationPiles, int seed, CancellationToken ct)
        {
            Clear();
            if (ct.IsCancellationRequested) return UniTask.FromCanceled(ct);

            // The stage goes up only once everything is ready: left on without a show, it would catch every tap.
            realCards = FlyerDeck.TopsFirst(foundationPiles);
            var flyers = (realCards.Count > 0) ? LeavingThePiles() : FlyerDeck.FromBelow(((RectTransform)transform).rect.height);
            show = WinShowFactory.Create(kind, flyers, seed);
            SetUpCards(flyers);

            time = 0f;
            nextSound = 0;
            emblemHandedOver = false;
            phase = Phase.Playing;
            gameObject.SetActive(true);
            var played = BeginWait(ct);
            Advance(0f);
            return played;
        }

        /// <summary>Jumps to the last picture; the show then completes as if it had played. Wired to the tap area and to Back.</summary>
        public void Skip()
        {
            if ((phase != Phase.Playing) || (time < SkipGuardSeconds)) return;

            nextSound = show.Sounds.Count;
            time = show.Duration;
            Draw();
            Finish();
        }

        /// <summary>Takes the emblem off the stage because the win panel carries it on.</summary>
        public void HandOverEmblem()
        {
            emblemHandedOver = true;
            emblem.Apply(EmblemPose.Hidden);
        }

        /// <summary>Fades the stage away behind the opened panel, then switches it off.</summary>
        public UniTask LiftAsync(CancellationToken ct)
        {
            if (phase == Phase.Down) return UniTask.CompletedTask;

            phase = Phase.Lifting;
            liftTime = 0f;
            return BeginWait(ct);
        }

        /// <summary>Takes the stage down at once. Does nothing when it is down.</summary>
        public void Clear()
        {
            if ((this == null) || (phase == Phase.Down)) return;

            phase = Phase.Down;
            cancellation.Dispose();
            show = null;
            realCards = Array.Empty<UICard>();
            group.alpha = 1f;
            gameObject.SetActive(false);
            TakePending()?.TrySetCanceled();
        }

        /// <summary>How much of the stage is left a moment into its fade. Slow at both ends, where the panel's own scrim would otherwise not make up for it and the table would flash.</summary>
        /// <param name="seconds">Time since the panel opened.</param>
        internal static float LiftAlpha(float seconds) => 1f - ShowEasing.SmoothInOut(ShowEasing.Progress(seconds, 0f, LiftSeconds));

        internal void Advance(float deltaTime)
        {
            if (phase == Phase.Down) return;

            try
            {
                Step(deltaTime);
            }
            catch (Exception e)
            {
                // Otherwise the show would fail again every frame, never end, and keep the result panel from opening.
                Fail(e);
            }
        }

        private void Update() => Advance(Time.deltaTime);

        private void OnDestroy()
        {
            phase = Phase.Down;
            cancellation.Dispose();
            TakePending()?.TrySetCanceled();
            soundSubject.Dispose();
        }

        private void Step(float deltaTime)
        {
            time += Mathf.Min(deltaTime, LongestStep);
            if (phase == Phase.Playing) MakeSounds();
            if (phase == Phase.Lifting) Lift(deltaTime);
            Draw();

            if ((phase == Phase.Playing) && (time >= show.Duration)) Finish();
            else if ((phase == Phase.Lifting) && (liftTime >= LiftSeconds)) EndLift();
        }

        private void Fail(Exception error)
        {
            var waiting = TakePending();
            Clear();
            if ((waiting == null) || !waiting.TrySetException(error)) Debug.LogException(error);
        }

        private UniTask BeginWait(CancellationToken ct)
        {
            cancellation.Dispose();
            pending = new UniTaskCompletionSource();
            var task = pending.Task;
            cancellation = ct.Register(Clear);
            return task;
        }

        private UniTaskCompletionSource TakePending()
        {
            var taken = pending;
            pending = null;
            return taken;
        }

        private void Finish()
        {
            phase = Phase.Holding;
            TakePending().TrySetResult();
        }

        private void Lift(float deltaTime)
        {
            liftTime += deltaTime;
            group.alpha = LiftAlpha(liftTime);
        }

        private void EndLift()
        {
            var lifted = TakePending();
            Clear();
            lifted.TrySetResult();
        }

        private void MakeSounds()
        {
            while ((nextSound < show.Sounds.Count) && (show.Sounds[nextSound].Time <= time))
                soundSubject.OnNext(show.Sounds[nextSound++].Key);
        }

        private void Draw()
        {
            var shade = scrim.color;
            shade.a = show.ScrimAlpha * ShowEasing.Progress(time, 0f, ScrimSeconds);
            scrim.color = shade;

            for (int i = 0; i < cards.Count; i++) Place(i, show.CardAt(i, time));
            HideRealCards();
            if (!emblemHandedOver) emblem.Apply(EmblemNow());

            sparksBehind.Clear();
            sparksInFront.Clear();
            show.AddLight(time, sparksBehind, sparksInFront);
            lightBehind.Show(sparksBehind);
            lightInFront.Show(sparksInFront);
        }

        private EmblemPose EmblemNow()
        {
            var pose = show.EmblemAt(time);
            if (phase != Phase.Lifting) return pose;

            float growth = 1f + (LiftedEmblemGrowth * ShowEasing.Progress(liftTime, 0f, LiftSeconds));
            return new EmblemPose(pose.Position, pose.Scale * growth, pose.Alpha);
        }

        private void Place(int flyer, in CardPose pose)
        {
            cards[flyer].Apply(pose);
            if (raised[flyer] == pose.IsRaised) return;

            raised[flyer] = pose.IsRaised;
            if (pose.IsRaised) cards[flyer].transform.SetAsLastSibling();
            else cards[flyer].transform.SetSiblingIndex(SettledBehind(flyer));
        }

        /// <summary>Settled cards lie in launch order, the first in front, with the raised ones above them all.</summary>
        private int SettledBehind(int flyer)
        {
            int behind = 0;
            for (int i = flyer + 1; i < raised.Length; i++)
                if (!raised[i]) behind++;
            return behind;
        }

        /// <summary>
        /// Takes the launched cards off their piles. Set anew every frame, so that what is hidden follows from the time alone
        /// and a card that something else shows again does not stay.
        /// </summary>
        private void HideRealCards()
        {
            if (realCards.Count == 0) return;

            int launched = 0;
            while ((launched < FlyerDeck.Count) && (show.LaunchTime(launched) <= time)) launched++;
            int gone = FlyerDeck.FirstEntry(launched, realCards.Count);
            for (int i = 0; i < gone; i++)
                if (realCards[i] != null) realCards[i].SetVisible(false);
        }

        private FlyerStart[] LeavingThePiles()
        {
            var flyers = new FlyerStart[FlyerDeck.Count];
            for (int i = 0; i < flyers.Length; i++)
            {
                var card = realCards[FlyerDeck.FirstEntry(i, realCards.Count)];
                flyers[i] = new FlyerStart(
                    card.GetCard(),
                    transform.InverseTransformPoint(card.rectTransform.position),
                    card.rectTransform.lossyScale.x / transform.lossyScale.x);
            }

            return flyers;
        }

        private void SetUpCards(IReadOnlyList<FlyerStart> flyers)
        {
            while (cards.Count < flyers.Count) cards.Add(Instantiate(cardPrefab, cardRoot));

            for (int i = flyers.Count - 1; i >= 0; i--)
            {
                spriteSet.TryGetFrontSprite(flyers[i].Card, out var face);
                cards[i].SetFace(face);
                cards[i].Apply(CardPose.Hidden);
                cards[i].transform.SetAsLastSibling();
                raised[i] = false;
            }
        }

        [Button("Preview Tower", EButtonEnableMode.Playmode)]
        private void PreviewTower() => PreviewAsync(WinShowKind.Tower).Forget();

        [Button("Preview Carousel", EButtonEnableMode.Playmode)]
        private void PreviewCarousel() => PreviewAsync(WinShowKind.Carousel).Forget();

        [Button("Preview Fireworks", EButtonEnableMode.Playmode)]
        private void PreviewFireworks() => PreviewAsync(WinShowKind.Fireworks).Forget();

        private async UniTaskVoid PreviewAsync(WinShowKind kind)
        {
            try
            {
                await PlayAsync(kind, Array.Empty<IReadOnlyList<UICard>>(), ForcedSeed, CancellationToken.None);
                await LiftAsync(CancellationToken.None);
            }
            catch (OperationCanceledException) { }
        }
    }
}
