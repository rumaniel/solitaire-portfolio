using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>Pins the shared sheet kit: every part exists, carries the design tokens and is built the way panels rely on.</summary>
    [TestFixture]
    public class UiKitPrefabTests
    {
        private const string Buttons = "Assets/Prefabs/UI/Button/";
        private const string ButtonPrimary = Buttons + "Button Primary.prefab";
        private const string ButtonSecondary = Buttons + "Button Secondary.prefab";
        private const string ButtonSecondaryTall = Buttons + "Button Secondary Tall.prefab";
        private const string ButtonText = Buttons + "Button Text.prefab";
        private const string CheckRow = UiPrefabRules.Kit + "CheckRow.prefab";
        private const string ToggleRow = "Assets/Prefabs/UI/SettingToggleRow.prefab";
        private const string HudStat = "Assets/Prefabs/InGame/Hud/HudStat.prefab";
        private const string Sheet = UiPrefabRules.Kit + "Sheet.prefab";
        private const float MinTextSize = 30f;

        private static readonly Color32 White = new(255, 255, 255, 255);

        private static readonly string[] KitPrefabs =
        {
            Sheet,
            UiPrefabRules.Kit + "Sheet Tall.prefab",
            UiPrefabRules.Kit + "SheetHeader.prefab",
            UiPrefabRules.Kit + "ScrollBody.prefab",
            UiPrefabRules.Kit + "IconButton.prefab",
            UiPrefabRules.Kit + "SectionLabel.prefab",
            UiPrefabRules.Kit + "Row.prefab",
            UiPrefabRules.Kit + "ListGroup.prefab",
            UiPrefabRules.Kit + "ListRow.prefab",
            UiPrefabRules.Kit + "ListRow Nav.prefab",
            UiPrefabRules.Kit + "Chip.prefab",
            UiPrefabRules.Kit + "StatsRow.prefab",
            ButtonPrimary,
            ButtonSecondary,
            ButtonSecondaryTall,
            ButtonText,
            CheckRow,
            ToggleRow,
        };

        [TestCaseSource(nameof(KitPrefabs))]
        public void KitPrefab_Exists(string path)
        {
            UiPrefabRules.Load(path);
        }

        [TestCaseSource(nameof(KitPrefabs))]
        public void Kit_TextIsAtLeast30(string path)
        {
            foreach (var text in UiPrefabRules.Load(path).GetComponentsInChildren<TMP_Text>(true))
                Assert.GreaterOrEqual(text.fontSize, MinTextSize, $"{path}: {text.name}");
        }

        [Test]
        public void Sheet_HasTokens()
        {
            var root = UiPrefabRules.Load(Sheet);

            Assert.AreEqual(UiTokens.Scrim, ColorOf(root, "Scrim"));
            Assert.AreEqual("ui_fill_r72", SpriteOf(root, "Safe/Card/Surface"));
            Assert.AreEqual(new Color32(20, 49, 41, 255), ColorOf(root, "Safe/Card/Surface"));
            Assert.AreEqual("ui_line_r72", SpriteOf(root, "Safe/Card/Line"));
            Assert.AreEqual(new Color32(255, 255, 255, 66), ColorOf(root, "Safe/Card/Line"));
            Assert.AreEqual("ui_shadow_r72", SpriteOf(root, "Safe/Card/Shadow"));
            Child(root, "Safe/Card/Content");

            var card = (RectTransform)Child(root, "Safe/Card").transform;
            Assert.AreEqual(0f, card.anchorMin.x);
            Assert.AreEqual(1f, card.anchorMax.x);
            Assert.AreEqual(80f, card.offsetMin.x);
            Assert.AreEqual(-80f, card.offsetMax.x);
        }

        [Test]
        public void SheetTall_IsVariantOfSheet()
        {
            var root = UiPrefabRules.Load(UiPrefabRules.Kit + "Sheet Tall.prefab");

            Assert.IsTrue(UiPrefabRules.ComesFrom(root, Sheet));
            Assert.IsTrue(UiPrefabRules.ComesFrom(Child(root, "Safe/Card/Content/Header"), UiPrefabRules.Kit + "SheetHeader.prefab"));
            Assert.IsTrue(UiPrefabRules.ComesFrom(Child(root, "Safe/Card/Content/Scroll"), UiPrefabRules.Kit + "ScrollBody.prefab"));
            Child(root, "Safe/Card/Content/Scroll/Viewport/Body");
        }

        [Test]
        public void ButtonPrimary_IsAccent()
        {
            var root = UiPrefabRules.Load(ButtonPrimary);
            var label = Child(root, "Text").GetComponent<TMP_Text>();

            Assert.AreEqual("ui_fill_r72", root.GetComponent<Image>().sprite.name);
            Assert.AreEqual(UiTokens.Accent, (Color32)root.GetComponent<Image>().color);
            Assert.AreEqual(152f, root.GetComponent<LayoutElement>().preferredHeight);
            Assert.AreEqual(44f, label.fontSize);
            Assert.IsTrue((label.fontStyle & FontStyles.Bold) != 0);
            Assert.AreEqual(UiTokens.OnAccent, (Color32)label.color);
            Assert.AreEqual(89, ((Color32)root.GetComponent<Button>().colors.disabledColor).a);
            Child(root, "Icon");
        }

        [Test]
        public void ButtonSecondary_IsInset()
        {
            var root = UiPrefabRules.Load(ButtonSecondary);
            var label = Child(root, "Text").GetComponent<TMP_Text>();

            Assert.AreEqual(new Color32(255, 255, 255, 14), (Color32)root.GetComponent<Image>().color);
            Assert.AreEqual("ui_line_r44", SpriteOf(root, "Line"));
            Assert.AreEqual(128f, root.GetComponent<LayoutElement>().preferredHeight);
            Assert.AreEqual(36f, label.fontSize);
            Assert.AreEqual(White, (Color32)label.color);
            Child(root, "Icon");
        }

        [Test]
        public void ButtonSecondaryTall_IsVariant()
        {
            var root = UiPrefabRules.Load(ButtonSecondaryTall);

            Assert.IsTrue(UiPrefabRules.ComesFrom(root, ButtonSecondary));
            Assert.AreEqual(200f, root.GetComponent<LayoutElement>().preferredHeight);
            Assert.AreEqual(32f, Child(root, "Text").GetComponent<TMP_Text>().fontSize);
            Assert.IsTrue(Child(root, "Icon").activeSelf);
        }

        /// <summary>A tappable list row for an agreement: the whole row toggles a check box; Toggle fades one graphic, so "on" is one sprite.</summary>
        [Test]
        public void CheckRow_FollowsTheSpec()
        {
            var root = UiPrefabRules.Load(CheckRow);
            Assert.IsTrue(UiPrefabRules.ComesFrom(root, UiPrefabRules.Kit + "ListRow.prefab"), "not a ListRow variant");
            Assert.AreEqual(108f, root.GetComponent<LayoutElement>().preferredHeight, "a tappable row is as tall as ListRow Nav");
            Assert.IsTrue(root.GetComponent<Graphic>()?.raycastTarget ?? false, "the row itself takes the tap");

            var toggle = root.GetComponent<Toggle>();
            Assert.IsNotNull(toggle, "no Toggle on the row");
            Assert.IsFalse(toggle.isOn);
            var box = Child(root, "Box").GetComponent<Image>();
            var check = Child(root, "Box/Check").GetComponent<Image>();
            Assert.AreEqual(box, toggle.targetGraphic);
            Assert.AreEqual(check, toggle.graphic);
            Assert.AreEqual(new Vector2(56f, 56f), ((RectTransform)box.transform).sizeDelta);
            Assert.AreEqual("ui_checkbox_off", box.sprite.name);
            Assert.AreEqual(new Color32(255, 255, 255, 115), (Color32)box.color);
            Assert.AreEqual("ui_checkbox_on", check.sprite.name);
            Assert.AreEqual(White, (Color32)check.color);

            var label = Child(root, "Label").GetComponent<TMP_Text>();
            Assert.AreEqual(36f, label.fontSize);
            Assert.AreEqual(White, (Color32)label.color);
            Assert.AreEqual(TextWrappingModes.NoWrap, label.textWrappingMode);
            Assert.AreEqual(TextOverflowModes.Ellipsis, label.overflowMode);
            Assert.Greater(((RectTransform)label.transform).offsetMin.x, ((RectTransform)box.transform).anchoredPosition.x + 56f, "the label starts after the box");
            Assert.IsFalse(Child(root, "Value").activeSelf, "a check row has no value text");
        }

        /// <summary>A quiet action under a primary: no fill, no outline, secondary text; the label carries the press tint.</summary>
        [Test]
        public void ButtonText_HasNoFill()
        {
            var root = UiPrefabRules.Load(ButtonText);
            Assert.IsTrue(UiPrefabRules.ComesFrom(root, ButtonSecondary), "not a Button Secondary variant");
            Assert.AreEqual(0, ((Color32)root.GetComponent<Image>().color).a, "fill is visible");
            Assert.IsTrue(root.GetComponent<Image>().raycastTarget, "the invisible fill must still take the tap");
            Assert.IsFalse(Child(root, "Line").activeSelf, "outline is visible");
            Assert.IsFalse(Child(root, "Icon").activeSelf);

            var label = Child(root, "Text").GetComponent<TMP_Text>();
            Assert.AreEqual(34f, label.fontSize);
            Assert.AreEqual(new Color32(255, 255, 255, 158), (Color32)label.color);
            Assert.AreEqual(label, root.GetComponent<Button>().targetGraphic);
        }

        [Test]
        public void SettingToggleRow_UsesSwitch()
        {
            var root = UiPrefabRules.Load(ToggleRow);
            var graphic = root.GetComponent<Toggle>().graphic;

            Assert.IsNotNull(graphic, "Toggle.graphic is not bound");
            Assert.AreEqual(Child(root, "Switch/On"), graphic.gameObject);
            Assert.AreEqual("ui_switch_on", ((Image)graphic).sprite.name);
            Assert.AreEqual("ui_switch_off", SpriteOf(root, "Switch/Off"));
            Assert.IsNull(root.transform.Find("Checkmark"), "the old checkmark square is still there");
        }

        [Test]
        public void StatsRow_HoldsThreeHudStats()
        {
            var root = UiPrefabRules.Load(UiPrefabRules.Kit + "StatsRow.prefab");

            foreach (var name in new[] { "Score", "Time", "Moves" })
                Assert.IsTrue(UiPrefabRules.ComesFrom(Child(root, name), HudStat), $"{name} is not a HudStat");
        }

        private static GameObject Child(GameObject root, string path)
        {
            var child = root.transform.Find(path);
            Assert.IsNotNull(child, $"{root.name} has no child at {path}");
            return child.gameObject;
        }

        private static Color32 ColorOf(GameObject root, string path) => Child(root, path).GetComponent<Image>().color;

        private static string SpriteOf(GameObject root, string path)
        {
            var sprite = Child(root, path).GetComponent<Image>().sprite;
            Assert.IsNotNull(sprite, $"{path} has no sprite");
            return sprite.name;
        }
    }
}
