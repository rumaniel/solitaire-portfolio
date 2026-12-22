using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>Pins the Lobby scene's layout: table felt behind, one scroll area between two fixed bars, sheets on top.</summary>
    [TestFixture]
    public class LobbySceneTests
    {
        private const string Lobby = "Assets/Scenes/Lobby.unity";
        private const string IconButton = UiPrefabRules.Kit + "IconButton.prefab";
        private static readonly string[] TileNames = { "Klondike Draw 1", "Klondike Draw 3", "Easthaven", "Spider", "Pyramid", "Tripeaks" };

        private UnityEngine.SceneManagement.Scene scene;
        private Transform canvas;
        private SerializedObject lobby;

        [SetUp]
        public void OpenLobby()
        {
            scene = UiPrefabRules.OpenScene(Lobby);
            var roots = scene.GetRootGameObjects();
            canvas = roots.Single(root => root.name == "Canvas").transform;
            lobby = new SerializedObject(roots.Select(root => root.GetComponentInChildren<Scene.Lobby.LobbyComponent>(true)).First(found => found != null));
        }

        [TearDown]
        public void CloseLobby()
        {
            UiPrefabRules.CloseScene(scene);
        }

        [Test]
        public void Canvas_MatchesWidthAndDoesNotScroll()
        {
            Assert.AreEqual(0f, canvas.GetComponent<CanvasScaler>().matchWidthOrHeight);
            Assert.IsNull(canvas.GetComponent<ScrollRect>(), "a ScrollRect on the canvas also takes drags that start on an open sheet");
        }

        [Test]
        public void Background_ShowsTheTableTheme()
        {
            var background = canvas.Find("Background");
            Assert.IsNotNull(background, "no Background");

            // Found by name: the view derives from a base class in an assembly the tests do not reference.
            var view = background.GetComponents<MonoBehaviour>().SingleOrDefault(behaviour => behaviour.GetType().FullName == "Component.Table.TableBackgroundView");
            Assert.IsNotNull(view, "no TableBackgroundView");
            Assert.AreEqual(background.GetComponent<Image>(), new SerializedObject(view).FindProperty("target").objectReferenceValue);
            Assert.AreNotEqual(new Color32(75, 29, 102, 255), (Color32)background.GetComponent<Image>().color, "still the old purple");
            Assert.IsFalse(background.GetComponent<Image>().raycastTarget);
        }

        [Test]
        public void Scroll_HoldsTheSlotsAndGridInOrder()
        {
            var scroll = canvas.Find("Safe/Scroll");
            Assert.IsNotNull(scroll, "no Safe/Scroll");
            Assert.IsTrue(UiPrefabRules.ComesFrom(scroll.gameObject, UiPrefabRules.Kit + "ScrollBody.prefab"));

            var body = scroll.GetComponent<ScrollRect>().content;
            CollectionAssert.AreEqual(
                new[] { "DailyActiveSlot", "GamesLabel", "GameGrid", "DailyExpiredSlot" },
                body.Cast<Transform>().Select(child => child.name).ToArray());
            Assert.AreEqual(body, ((RectTransform)lobby.FindProperty("dailyActiveSlot").objectReferenceValue).parent);
            Assert.AreEqual(body, ((RectTransform)lobby.FindProperty("dailyExpiredSlot").objectReferenceValue).parent);
        }

        [Test]
        public void Scroll_SitsBetweenTheBars()
        {
            var scroll = (RectTransform)canvas.Find("Safe/Scroll");
            Assert.AreEqual(Vector2.zero, scroll.anchorMin);
            Assert.AreEqual(Vector2.one, scroll.anchorMax);
            Assert.AreEqual(150f, scroll.offsetMin.y, "bottom edge at the bottom bar's inner edge");
            Assert.AreEqual(-150f, scroll.offsetMax.y, "top edge at the top bar's inner edge");

            // The bars pad outward from the safe rectangle, so Safe has to be that rectangle on both edges:
            // with the top edge off, the top bar's title and buttons sit in the notch.
            var fitter = new SerializedObject(canvas.Find("Safe").GetComponent<Component.Core.SafeAreaFitter>());
            Assert.IsTrue(fitter.FindProperty("applyTop").boolValue, "Safe ignores the top inset");
            Assert.IsTrue(fitter.FindProperty("applyBottom").boolValue, "Safe ignores the bottom inset");
            Assert.AreEqual(150f, ((RectTransform)canvas.Find("Safe/TopBar")).sizeDelta.y);
            Assert.AreEqual(150f, ((RectTransform)canvas.Find("Safe/BottomBar")).sizeDelta.y);
        }

        [Test]
        public void Tiles_AllUseTheTileFill()
        {
            var tiles = lobby.FindProperty("tiles");
            Assert.AreEqual(6, tiles.arraySize);
            for (int i = 0; i < tiles.arraySize; i++)
            {
                var fill = ((MonoBehaviour)tiles.GetArrayElementAtIndex(i).objectReferenceValue).GetComponent<Image>();
                Assert.AreEqual("ui_fill_r72", fill.sprite.name, fill.name);
                Assert.AreEqual(UiTokens.TileFill, (Color32)fill.color, $"{fill.name} keeps a colour of its own");
            }
        }

        /// <summary>Every translated label the Lobby draws itself has a key and writes into a text; a dropped key or call leaves baked English.</summary>
        [Test]
        public void Lobby_LabelsAreKeyedAndWired()
        {
            var labels = canvas.Find("Safe").GetComponentsInChildren<UnityEngine.Localization.Components.LocalizeStringEvent>(true);
            var owners = labels.Select(label => label.transform.parent.name + "/" + label.name).OrderBy(name => name, System.StringComparer.Ordinal);
            var expected = new[] { "Body/GamesLabel", "Column/Overline", "Column/StatusText", "Content/Label", "Content/Title", "StreakRow/StreakChip" }
                .Concat(TileNames.Select(tile => tile + "/TitleText"))
                .Concat(Enumerable.Repeat("ComingSoonOverlay/Text", TileNames.Length))
                .Concat(Enumerable.Repeat("ContinueBadge/Text", TileNames.Length))
                .OrderBy(name => name, System.StringComparer.Ordinal);
            CollectionAssert.AreEqual(expected, owners);

            foreach (var label in labels)
            {
                Assert.IsFalse(label.StringReference.IsEmpty, $"{label.name} has no string key");
                Assert.AreEqual(1, label.OnUpdateString.GetPersistentEventCount(), label.name);
                Assert.AreEqual("set_text", label.OnUpdateString.GetPersistentMethodName(0), label.name);
                Assert.IsInstanceOf<TMP_Text>(label.OnUpdateString.GetPersistentTarget(0), label.name);
            }
        }

        [Test]
        public void Grid_IsTwoColumnsOf468()
        {
            var grid = canvas.Find("Safe/Scroll").GetComponent<ScrollRect>().content.Find("GameGrid").GetComponent<GridLayoutGroup>();
            var padding = grid.transform.parent.GetComponent<VerticalLayoutGroup>().padding;

            Assert.AreEqual(new Vector2(468f, 464f), grid.cellSize);
            Assert.AreEqual(GridLayoutGroup.Constraint.FixedColumnCount, grid.constraint);
            Assert.AreEqual(2, grid.constraintCount);
            Assert.AreEqual(new Vector2(32f, 32f), grid.spacing);
            Assert.AreEqual(TextAnchor.UpperCenter, grid.childAlignment);
            Assert.AreEqual(1080f, (2f * grid.cellSize.x) + grid.spacing.x + padding.left + padding.right);
        }

        [Test]
        public void TopBar_BindsBothButtons()
        {
            var bar = canvas.Find("Safe/TopBar");
            Assert.IsNotNull(bar, "no Safe/TopBar");
            Assert.IsTrue(UiPrefabRules.ComesFrom(bar.gameObject, UiPrefabRules.Kit + "Bar.prefab"));

            AssertIconButton("achievementsButton", "ui_emoji_events", bar);
            AssertIconButton("settingsButton", "hud_settings", bar);

            var title = bar.Find("Content/Title").GetComponent<TMP_Text>();
            Assert.AreEqual(76f, title.fontSize);
            Assert.AreEqual(FontStyles.Bold, title.fontStyle);
        }

        /// <summary>A tap between the two icons must belong to one of them, not to whichever is drawn last.</summary>
        [Test]
        public void TopBar_HitAreasDoNotOverlap()
        {
            var achievements = (RectTransform)((Button)lobby.FindProperty("achievementsButton").objectReferenceValue).transform;
            var settings = (RectTransform)((Button)lobby.FindProperty("settingsButton").objectReferenceValue).transform;
            Assert.AreEqual(achievements.parent, settings.parent);
            Assert.AreEqual(achievements.anchorMin, settings.anchorMin, "compared in one frame only when both hang from the same anchor");
            Assert.AreEqual(achievements.pivot, settings.pivot);

            float gap = Mathf.Abs(settings.anchoredPosition.x - achievements.anchoredPosition.x);
            Assert.GreaterOrEqual(gap, (achievements.sizeDelta.x + settings.sizeDelta.x) / 2f);
        }

        /// <summary>A layout group still spaces an empty but active slot, so only the slot holding the daily card may be on.</summary>
        [Test]
        public void Scroll_OnlyTheSlotHoldingTheDailyCardIsOn()
        {
            foreach (var slot in new[] { "DailyActiveSlot", "DailyExpiredSlot" })
            {
                var found = (RectTransform)lobby.FindProperty(char.ToLowerInvariant(slot[0]) + slot.Substring(1)).objectReferenceValue;
                Assert.IsNotNull(found, $"{slot} is not bound");
                Assert.AreEqual(found.childCount > 0, found.gameObject.activeSelf, slot);
            }
        }

        /// <summary>The view shows the coming-soon cover through its alpha, so no tile may switch the cover's object off.</summary>
        [Test]
        public void Tiles_KeepTheComingSoonCoverOn()
        {
            var tiles = lobby.FindProperty("tiles");
            for (int i = 0; i < tiles.arraySize; i++)
            {
                var tile = (MonoBehaviour)tiles.GetArrayElementAtIndex(i).objectReferenceValue;
                var cover = (CanvasGroup)new SerializedObject(tile).FindProperty("comingSoonOverlay").objectReferenceValue;
                Assert.IsTrue(cover.gameObject.activeSelf, tile.name);
            }
        }

        [Test]
        public void BottomBar_IsThePlayWithCodeButton()
        {
            var button = (Button)lobby.FindProperty("playWithCodeButton").objectReferenceValue;
            Assert.IsNotNull(button, "playWithCodeButton is not bound");
            Assert.AreEqual(canvas.Find("Safe/BottomBar"), button.transform);
            Assert.IsTrue(UiPrefabRules.ComesFrom(button.gameObject, UiPrefabRules.Kit + "Bar Bottom.prefab"));
            Assert.IsNotNull(button.targetGraphic);
            Assert.AreEqual(36f, button.transform.Find("Content/Label").GetComponent<TMP_Text>().fontSize);
            Assert.AreEqual("ui_pin", button.transform.Find("Content/Icon").GetComponent<Image>().sprite.name);
        }

        [Test]
        public void Lobby_BarsAreDrawnOverTheScroll()
        {
            var safe = canvas.Find("Safe");
            Assert.Less(safe.Find("Scroll").GetSiblingIndex(), safe.Find("TopBar").GetSiblingIndex());
            Assert.Less(safe.Find("Scroll").GetSiblingIndex(), safe.Find("BottomBar").GetSiblingIndex());
            Assert.Less(canvas.Find("Background").GetSiblingIndex(), safe.GetSiblingIndex());
            Assert.Less(safe.GetSiblingIndex(), canvas.Find("Panel").GetSiblingIndex());
        }

        /// <summary>Everything the Lobby draws itself (the sheets have their own tests) follows the look rules.</summary>
        [Test]
        public void Lobby_HasNoLegacyLook()
        {
            foreach (var part in new[] { "Background", "Safe" })
            {
                var root = canvas.Find(part);
                Assert.IsNotNull(root, $"no {part}");
                UiPrefabRules.AssertNoLegacyLook(root.gameObject, part);
                UiPrefabRules.AssertTextIsAtLeast30(root.gameObject, part);
            }
        }

        private void AssertIconButton(string field, string sprite, Transform bar)
        {
            var button = (Button)lobby.FindProperty(field).objectReferenceValue;
            Assert.IsNotNull(button, $"{field} is not bound");
            Assert.IsTrue(UiPrefabRules.ComesFrom(button.gameObject, IconButton), $"{field} is not an IconButton");
            Assert.IsTrue(button.transform.IsChildOf(bar), $"{field} is not in the top bar");
            Assert.AreEqual(sprite, button.transform.Find("Icon").GetComponent<Image>().sprite.name);
        }
    }
}
