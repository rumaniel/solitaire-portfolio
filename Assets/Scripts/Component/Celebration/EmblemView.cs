using UnityEngine;

namespace Component.Celebration
{
    /// <summary>The brand emblem that a show gathers into and that lands on the win panel.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class EmblemView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;

        public RectTransform RectTransform => (RectTransform)transform;

        public void Apply(in EmblemPose pose)
        {
            if (gameObject.activeSelf != pose.IsVisible) gameObject.SetActive(pose.IsVisible);
            if (!pose.IsVisible) return;

            transform.localPosition = pose.Position;
            transform.localScale = new Vector3(pose.Scale, pose.Scale, 1f);
            group.alpha = pose.Alpha;
        }
    }
}
