using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Component.Core
{
    /// <summary>
    /// Makes a ScrollRect as tall as its content up to <see cref="maxHeight"/>, so a sheet hugs a short list
    /// and starts scrolling only once the list outgrows the cap.
    /// </summary>
    [RequireComponent(typeof(ScrollRect))]
    public class ScrollHeightCap : UIBehaviour, ILayoutElement
    {
        [SerializeField] private float maxHeight = 1200f;

        private ScrollRect scrollRect;
        private float cappedHeight;

        public float minWidth => -1f;
        public float preferredWidth => -1f;
        public float flexibleWidth => -1f;
        public float minHeight => cappedHeight;
        public float preferredHeight => cappedHeight;
        public float flexibleHeight => 0f;

        // Above a plain LayoutElement (priority 1) on the same object, so the kit's flexible height does not stretch the sheet.
        public int layoutPriority => 2;

        public void CalculateLayoutInputHorizontal() { }

        public void CalculateLayoutInputVertical()
        {
            if (scrollRect == null) scrollRect = GetComponent<ScrollRect>();
            var content = scrollRect.content;
            if (content == null)
            {
                cappedHeight = 0f;
                return;
            }

            // The content is its own layout root and is rebuilt after this (shallower) one in the same pass,
            // so its cached preferred height is stale here unless it is rebuilt first.
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            cappedHeight = Mathf.Min(LayoutUtility.GetPreferredHeight(content), maxHeight);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
        }

        protected override void OnDisable()
        {
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
            base.OnDisable();
        }
    }
}
