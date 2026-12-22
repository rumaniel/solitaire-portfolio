using UnityEngine;
using UnityEngine.UI;

namespace Component.Celebration
{
    /// <summary>A card of a win show: a face and its shadow, with none of a table card's dragging or flipping.</summary>
    public sealed class FlyerCardView : MonoBehaviour
    {
        [SerializeField] private Image face;
        [SerializeField] private Image shadow;

        public void SetFace(Sprite sprite) => face.sprite = sprite;

        public void Apply(in CardPose pose)
        {
            if (gameObject.activeSelf != pose.IsVisible) gameObject.SetActive(pose.IsVisible);
            if (!pose.IsVisible) return;

            transform.localPosition = pose.Position;
            transform.localRotation = Quaternion.Euler(0f, 0f, pose.Angle);
            transform.localScale = new Vector3(pose.Scale, pose.Scale, 1f);
            face.canvasRenderer.SetAlpha(pose.Alpha);
            shadow.canvasRenderer.SetAlpha(pose.Alpha);
        }
    }
}
