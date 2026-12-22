using UnityEngine;
using UnityEngine.UI;

namespace Component.Celebration
{
    /// <summary>
    /// Flies a show's emblem from the stage to its place on the panel card. The panel draws it, as the stage lies
    /// behind the panel's scrim.
    /// </summary>
    public sealed class EmblemLanding : MonoBehaviour
    {
        [Tooltip("The emblem's place on the card; hidden until the flying one lands on it.")]
        [SerializeField] private Image icon;
        [SerializeField] private EmblemView flight;

        private Vector2 startPosition;
        private float startScale;
        private float time;
        private bool isFlying;

        private RectTransform Space => (RectTransform)flight.RectTransform.parent;

        /// <param name="from">The emblem the stage is holding.</param>
        public void Play(RectTransform from)
        {
            startPosition = Space.InverseTransformPoint(from.position);
            startScale = from.lossyScale.x / Space.lossyScale.x;
            time = 0f;
            isFlying = true;
            icon.canvasRenderer.SetAlpha(0f);
            Draw();
        }

        /// <summary>Puts the emblem in its place, wherever its flight was.</summary>
        public void Settle()
        {
            isFlying = false;
            icon.canvasRenderer.SetAlpha(1f);
            flight.Apply(EmblemPose.Hidden);
        }

        internal void Advance(float deltaTime)
        {
            if (!isFlying) return;

            time += deltaTime;
            if (time < PanelEntrance.OpeningSeconds) Draw();
            else Settle();
        }

        // After the card has been scaled for the frame, so the target is where the icon is drawn.
        private void LateUpdate() => Advance(Time.deltaTime);

        private void Draw()
        {
            float travelled = ShowEasing.InOutQuad(ShowEasing.Progress(time, 0f, PanelEntrance.OpeningSeconds));
            var place = icon.rectTransform;
            Vector2 target = Space.InverseTransformPoint(place.TransformPoint(place.rect.center));
            float targetScale = (place.rect.height / flight.RectTransform.rect.height) * (place.lossyScale.x / Space.lossyScale.x);
            flight.Apply(new EmblemPose(Vector2.Lerp(startPosition, target, travelled), Mathf.Lerp(startScale, targetScale, travelled), 1f));
        }
    }
}
