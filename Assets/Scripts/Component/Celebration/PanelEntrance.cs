using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Component.Celebration
{
    /// <summary>
    /// Opens a result panel after a win show: the scrim darkens, the card grows in and suits burst from behind it.
    /// Without a call to <see cref="Play"/> the panel just appears, which is how the Lobby shows it.
    /// </summary>
    public sealed class PanelEntrance : MonoBehaviour
    {
        /// <summary>How long the card moves, and how long it takes no taps.</summary>
        internal const float OpeningSeconds = 0.38f;

        private const float ScrimSeconds = 0.3f;
        private const float FadeSeconds = 0.22f;
        private const float StartScaleWithEmblem = 0.94f;
        private const float StartScaleAlone = 0.82f;

        [SerializeField] private Graphic scrim;
        [SerializeField] private RectTransform card;
        [SerializeField] private CanvasGroup cardGroup;
        [SerializeField] private SparkGraphic burst;

        private readonly List<Spark> sparks = new();
        private PanelBurst pieces;
        private bool emblemLands;
        private float time;

        private bool IsPlaying => pieces != null;

        /// <summary>True while the card is still moving and its buttons take no taps.</summary>
        public bool IsOpening => IsPlaying && (time < OpeningSeconds);

        /// <param name="emblemLands">The show's emblem flies to the card, so the card itself moves less.</param>
        public void Play(bool emblemLands)
        {
            this.emblemLands = emblemLands;
            pieces = new PanelBurst(UnityEngine.Random.Range(0, int.MaxValue));
            time = 0f;
            Draw();
        }

        /// <summary>Puts the panel at rest, wherever its opening was.</summary>
        public void Settle()
        {
            pieces = null;
            scrim.canvasRenderer.SetAlpha(1f);
            card.localScale = Vector3.one;
            cardGroup.alpha = 1f;
            cardGroup.blocksRaycasts = true;
            burst.Show(Array.Empty<Spark>());
        }

        internal void Advance(float deltaTime)
        {
            if (!IsPlaying) return;

            time += deltaTime;
            if (time < PanelBurst.Duration) Draw();
            else Settle();
        }

        private void Update() => Advance(Time.deltaTime);

        private void Draw()
        {
            float opening = ShowEasing.Progress(time, 0f, OpeningSeconds);
            float scale = emblemLands
                ? Mathf.Lerp(StartScaleWithEmblem, 1f, ShowEasing.OutCubic(opening))
                : Mathf.LerpUnclamped(StartScaleAlone, 1f, ShowEasing.OutBack(opening));

            scrim.canvasRenderer.SetAlpha(ShowEasing.Progress(time, 0f, ScrimSeconds));
            card.localScale = new Vector3(scale, scale, 1f);
            cardGroup.alpha = ShowEasing.Progress(time, 0f, FadeSeconds);
            // Not interactable = false: that would show every button in its disabled colour.
            cardGroup.blocksRaycasts = !IsOpening;

            sparks.Clear();
            pieces.AddPieces(time, sparks);
            burst.Show(sparks);
        }
    }
}
