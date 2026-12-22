using Component.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>The scroll area follows its content up to the cap, then stops growing so the content scrolls.</summary>
    [TestFixture]
    public class ScrollHeightCapTests
    {
        private const float SkinTileHeight = 332f;
        private const float SkinRowSpacing = 24f;
        private const string SkinPanel = "Assets/Prefabs/UI/Panels/SkinPanel.prefab";

        private GameObject root;

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
        }

        [TestCase(1, 332f)]
        [TestCase(3, 1044f)]
        [TestCase(4, 1200f)]
        [TestCase(6, 1200f)]
        public void Height_FollowsContentUpToTheCap(int rows, float expected)
        {
            var cap = BuildScroll(rows);

            cap.CalculateLayoutInputVertical();

            Assert.AreEqual(expected, cap.preferredHeight, 0.01f);
            Assert.AreEqual(expected, cap.minHeight, 0.01f);
        }

        [Test]
        public void Height_IsZeroWithoutContent()
        {
            var cap = BuildScroll(2);
            cap.GetComponent<ScrollRect>().content = null;

            cap.CalculateLayoutInputVertical();

            Assert.AreEqual(0f, cap.preferredHeight);
        }

        [Test]
        public void SkinPanel_CapLeavesRoomForThreeRows()
        {
            var cap = UiPrefabRules.Load(SkinPanel).GetComponentInChildren<ScrollHeightCap>(true);
            var grid = cap.GetComponentInChildren<GridLayoutGroup>(true);
            var maxHeight = new UnityEditor.SerializedObject(cap).FindProperty("maxHeight").floatValue;

            var threeRows = (3f * grid.cellSize.y) + (2f * grid.spacing.y);
            Assert.AreSame(grid.transform.parent, cap.GetComponent<ScrollRect>().content, "the cap measures the object the grid sits in");
            Assert.GreaterOrEqual(maxHeight, threeRows);
            Assert.Less(maxHeight, threeRows + grid.cellSize.y, "a fourth row has to scroll");
        }

        /// <summary>A ScrollRect whose content stacks the given number of skin-tile-high rows.</summary>
        private ScrollHeightCap BuildScroll(int rows)
        {
            // HideAndDontSave keeps the objects out of the open scene, so they cannot mark it dirty.
            root = New("Scroll", null);
            var content = New("Content", root.transform);
            var stack = content.AddComponent<VerticalLayoutGroup>();
            stack.spacing = SkinRowSpacing;
            stack.childControlHeight = true;
            stack.childForceExpandHeight = false;
            for (int i = 0; i < rows; i++)
                New("Row", content.transform).AddComponent<LayoutElement>().preferredHeight = SkinTileHeight;

            var scroll = root.AddComponent<ScrollRect>();
            scroll.content = (RectTransform)content.transform;
            return root.AddComponent<ScrollHeightCap>();
        }

        private static GameObject New(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { hideFlags = HideFlags.HideAndDontSave };
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }
    }
}
