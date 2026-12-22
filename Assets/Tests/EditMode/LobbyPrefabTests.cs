using System.Linq;
using NUnit.Framework;
using Scene.Lobby.View;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.SmartFormat.PersistentVariables;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>Pins the Lobby's own parts: the game tile, the daily card and the bars.</summary>
    [TestFixture]
    public class LobbyPrefabTests
    {
        private const string GameTile = "Assets/Prefabs/Lobby/Grid Cell Item.prefab";
        private const string Chip = UiPrefabRules.Kit + "Chip.prefab";
        private const string DailyTile = "Assets/Prefabs/Lobby/DailyTile.prefab";
        private const string Bar = UiPrefabRules.Kit + "Bar.prefab";
        private const string BarBottom = UiPrefabRules.Kit + "Bar Bottom.prefab";

        [Test]
        public void GameTile_FollowsTheSpec()
        {
            var root = UiPrefabRules.Load(GameTile);

            var fill = root.GetComponent<Image>();
            Assert.AreEqual("ui_fill_r72", fill.sprite.name);
            Assert.AreEqual(UiTokens.TileFill, (Color32)fill.color);

            var line = root.transform.Find("Line");
            Assert.IsNotNull(line, "no Line child");
            Assert.AreEqual("ui_line_r56", line.GetComponent<Image>().sprite.name);
            Assert.AreEqual(UiTokens.TileLine, (Color32)line.GetComponent<Image>().color);
            Assert.IsNull(root.transform.Find("Border"), "the old gold border is still there");

            var icon = (RectTransform)root.transform.Find("Icon");
            Assert.AreEqual(new Vector2(200f, 200f), icon.sizeDelta);
            Assert.AreEqual(Vector3.one, icon.localScale, "a leftover scale draws the icon smaller than its rect says");

            var view = new SerializedObject(root.GetComponent<GameTileView>());
            Assert.IsNotNull(view.FindProperty("button").objectReferenceValue, "button");

            var title = (TMP_Text)view.FindProperty("titleText").objectReferenceValue;
            Assert.AreEqual(46f, title.fontSize);
            Assert.AreEqual(FontStyles.Bold, title.fontStyle);
            Assert.AreNotEqual(TextWrappingModes.NoWrap, title.textWrappingMode, "a two-line title needs wrapping");

            var overlay = (CanvasGroup)view.FindProperty("comingSoonOverlay").objectReferenceValue;
            Assert.AreEqual("ui_fill_r72", overlay.GetComponent<Image>().sprite.name);
            Assert.AreEqual(UiTokens.Scrim, (Color32)overlay.GetComponent<Image>().color);
            Assert.IsTrue(overlay.gameObject.activeSelf, "the view only sets the cover's alpha, so its object has to stay on");
            Assert.AreEqual(0f, overlay.alpha, "hidden until the view applies the coming-soon flag");
            Assert.IsFalse(overlay.blocksRaycasts, "an invisible cover would swallow every tap on the tile");
            var overlayText = overlay.GetComponentInChildren<TMP_Text>(true);
            Assert.AreEqual(38f, overlayText.fontSize);
            Assert.AreEqual(UiTokens.SecondaryText, (Color32)overlayText.color);
        }

        /// <summary>The top bar's hairline is on its lower edge and it pads into the top inset; the bottom bar mirrors both.</summary>
        [TestCase(Bar, 0f, true)]
        [TestCase(BarBottom, 1f, false)]
        public void Bar_FollowsTheSpec(string path, float hairlineEdge, bool padsTop)
        {
            var root = UiPrefabRules.Load(path);
            Assert.AreEqual(UiTokens.TileFill, (Color32)root.GetComponent<Image>().color);
            Assert.AreEqual(150f, ((RectTransform)root.transform).sizeDelta.y);

            var hairline = (RectTransform)root.transform.Find("Hairline");
            Assert.AreEqual(new Color32(255, 255, 255, 15), (Color32)hairline.GetComponent<Image>().color);
            Assert.AreEqual(2f, hairline.sizeDelta.y);
            Assert.AreEqual(hairlineEdge, hairline.anchorMin.y);
            Assert.AreEqual(hairlineEdge, hairline.anchorMax.y);

            var content = (RectTransform)root.transform.Find("Content");
            Assert.IsNotNull(content, "no Content child");
            Assert.AreEqual(150f, content.sizeDelta.y, "content keeps to the bar's own 150, clear of the inset");
            Assert.AreEqual(hairlineEdge, content.anchorMin.y, "content hangs from the bar's inner edge, away from the inset");
            Assert.AreEqual(hairlineEdge, content.anchorMax.y);

            var padding = new SerializedObject(root.GetComponent<Component.Core.SafeAreaPadding>());
            Assert.AreEqual(padsTop, padding.FindProperty("padTop").boolValue);
            Assert.AreEqual(!padsTop, padding.FindProperty("padBottom").boolValue);
        }

        [Test]
        public void DailyTile_FollowsTheSpec()
        {
            var root = UiPrefabRules.Load(DailyTile);

            var fill = root.GetComponent<Image>();
            Assert.AreEqual("ui_fill_r72", fill.sprite.name);
            Assert.AreEqual(UiTokens.TileFill, (Color32)fill.color);
            Assert.AreEqual("ui_line_r56", root.transform.Find("Line").GetComponent<Image>().sprite.name);
            Assert.IsNull(root.transform.Find("Border"), "the old border is still there");
            Assert.AreEqual(336f, root.GetComponent<LayoutElement>().minHeight);

            var view = new SerializedObject(root.GetComponent<DailyTileView>());
            Assert.IsNotNull(view.FindProperty("button").objectReferenceValue, "button");

            var date = (TMP_Text)view.FindProperty("dateText").objectReferenceValue;
            Assert.AreEqual(56f, date.fontSize);
            Assert.AreEqual(FontStyles.Bold, date.fontStyle);

            var status = Bound<LocalizeStringEvent>(view, "statusLocalizer").GetComponent<TMP_Text>();
            Assert.AreEqual(34f, status.fontSize);
            Assert.AreEqual(UiTokens.SecondaryText, (Color32)status.color);
            Assert.AreNotEqual(TextWrappingModes.NoWrap, status.textWrappingMode, "the completed state is two lines");

            var play = root.GetComponentsInChildren<Transform>(true).Single(part => part.name == "Play");
            Assert.AreEqual(UiTokens.Accent, (Color32)play.GetComponent<Image>().color);
            Assert.AreEqual(new Vector2(112f, 112f), ((RectTransform)play).sizeDelta);
            var arrow = play.Find("Icon").GetComponent<Image>();
            Assert.AreEqual("ui_play_arrow", arrow.sprite.name);
            Assert.AreEqual(UiTokens.OnAccent, (Color32)arrow.color);
        }

        /// <summary>The view hides the streak with streakLocalizer.gameObject.SetActive(false); that object must be the whole chip, or an empty pill stays behind.</summary>
        [Test]
        public void DailyTile_StreakChipHidesAsAWhole()
        {
            var view = new SerializedObject(UiPrefabRules.Load(DailyTile).GetComponent<DailyTileView>());
            var localizer = (LocalizeStringEvent)view.FindProperty("streakLocalizer").objectReferenceValue;
            var text = (TMP_Text)view.FindProperty("streakText").objectReferenceValue;

            Assert.IsTrue(UiPrefabRules.ComesFrom(localizer.gameObject, Chip), "the streak is not a Chip");
            Assert.IsNotNull(localizer.GetComponent<Image>(), "the event is not on the chip's own root");
            Assert.AreEqual(localizer.transform, text.transform.parent);
            Assert.IsNull(text.GetComponent<LocalizeStringEvent>(), "the chip text must not carry a second event");

            var table = AssetDatabase.LoadAssetAtPath<UnityEngine.Localization.Tables.StringTable>("Assets/Localization/Tables/UI_en.asset");
            Assert.AreEqual("lobby.daily.streak.label", table.SharedData.GetEntry(localizer.StringReference.TableEntryReference.KeyId).Key);
            AssertVariable<IntVariable>(localizer, "count");
            Assert.AreEqual(1, localizer.OnUpdateString.GetPersistentEventCount());
            Assert.AreEqual(text, localizer.OnUpdateString.GetPersistentTarget(0));
            Assert.AreEqual("set_text", localizer.OnUpdateString.GetPersistentMethodName(0));
            Assert.IsFalse(localizer.gameObject.activeSelf, "saved hidden, or \"Streak: 0 days\" shows until the first Apply");
        }

        /// <summary>The continue badge is a kit chip whose own text event holds the string; the view only supplies the time.</summary>
        [Test]
        public void GameTile_ContinueBadgeIsAChipDrivenByItsString()
        {
            var view = new SerializedObject(UiPrefabRules.Load(GameTile).GetComponent<GameTileView>());
            var badge = Bound<CanvasGroup>(view, "continueBadge");
            var localizer = Bound<LocalizeStringEvent>(view, "continueBadgeLocalizer");

            Assert.IsTrue(UiPrefabRules.ComesFrom(badge.gameObject, Chip), "the badge is not a Chip");
            Assert.IsTrue(localizer.transform.IsChildOf(badge.transform), "the badge's string is outside the badge");
            Assert.AreEqual(1, badge.GetComponentsInChildren<LocalizeStringEvent>(true).Length, "two events would both write the badge text");
            Assert.IsFalse(PrefabUtility.IsAddedComponentOverride(localizer), "use the chip's own text event, not an added one");
            Assert.AreEqual("lobby.continue_time", KeyOf(localizer.StringReference));
            AssertVariable<StringVariable>(localizer, "time");
            AssertWritesInto(localizer, localizer.GetComponent<TMP_Text>());
            Assert.AreEqual("ui_play_arrow", badge.transform.Find("Icon").GetComponent<Image>().sprite.name);
        }

        [Test]
        public void GameTile_ShowContinueBadgeFillsInTheTime()
        {
            WithInstance(GameTile, tile =>
            {
                var view = tile.GetComponent<GameTileView>();
                view.ShowContinueBadge(88f);

                var serialized = new SerializedObject(view);
                Assert.AreEqual(1f, Bound<CanvasGroup>(serialized, "continueBadge").alpha);
                Assert.AreEqual("1:28", Variable<StringVariable>(Bound<LocalizeStringEvent>(serialized, "continueBadgeLocalizer"), "time").Value);
            });
        }

        /// <summary>One event on the status line holds every variable; the view switches it between these strings.</summary>
        [Test]
        public void DailyTile_StatusIsDrivenByItsStrings()
        {
            var view = new SerializedObject(UiPrefabRules.Load(DailyTile).GetComponent<DailyTileView>());
            var localizer = Bound<LocalizeStringEvent>(view, "statusLocalizer");

            Assert.AreEqual("StatusText", localizer.name);
            Assert.IsFalse(localizer.enabled, "saved switched off, or its first string shows until the real state is applied");
            AssertWritesInto(localizer, localizer.GetComponent<TMP_Text>());
            AssertVariable<StringVariable>(localizer, "time");
            AssertVariable<IntVariable>(localizer, "score");
            AssertVariable<IntVariable>(localizer, "moves");

            Assert.AreEqual("lobby.daily.status.play", KeyOf(view, "notStartedStatus"));
            Assert.AreEqual("button.continue", KeyOf(view, "inProgressStatus"));
            Assert.AreEqual("lobby.continue_time", KeyOf(view, "inProgressTimedStatus"));
            Assert.AreEqual("lobby.daily.status.completed", KeyOf(view, "completedStatus"));
            Assert.AreEqual("lobby.daily.status.completed_record", KeyOf(view, "completedRecordStatus"));
        }

        [TestCase(DailyTileView.DailyState.NotStarted, false, -1f, "lobby.daily.status.play")]
        [TestCase(DailyTileView.DailyState.InProgress, false, 754f, "lobby.continue_time")]
        [TestCase(DailyTileView.DailyState.InProgress, false, -1f, "button.continue")]
        [TestCase(DailyTileView.DailyState.Completed, true, -1f, "lobby.daily.status.completed_record")]
        [TestCase(DailyTileView.DailyState.Completed, false, -1f, "lobby.daily.status.completed")]
        public void DailyTile_ApplyShowsTheStringOfItsState(DailyTileView.DailyState state, bool hasRecord, float elapsedSeconds, string expectedKey)
        {
            WithInstance(DailyTile, tile =>
            {
                var view = tile.GetComponent<DailyTileView>();
                var status = Bound<LocalizeStringEvent>(new SerializedObject(view), "statusLocalizer");

                // Start from another string, so an Apply that changes nothing cannot pass on the prefab's own key.
                var other = state == DailyTileView.DailyState.NotStarted ? DailyTileView.DailyState.Completed : DailyTileView.DailyState.NotStarted;
                view.Apply(other, "2026-11-24", 0);
                view.Apply(state, "2026-11-24", 0, hasRecord ? Record() : null, elapsedSeconds);

                Assert.AreEqual(expectedKey, KeyOf(status.StringReference));
                Assert.IsTrue(status.enabled, "the status line stays switched off");
            });
        }

        [Test]
        public void DailyTile_ApplyFillsInTheTimeAndTheRecord()
        {
            WithInstance(DailyTile, tile =>
            {
                var view = tile.GetComponent<DailyTileView>();
                var status = Bound<LocalizeStringEvent>(new SerializedObject(view), "statusLocalizer");

                view.Apply(DailyTileView.DailyState.InProgress, "2026-11-24", 0, null, 754f);
                Assert.AreEqual("12:34", Variable<StringVariable>(status, "time").Value);

                view.Apply(DailyTileView.DailyState.Completed, "2026-11-24", 0, Record());
                Assert.AreEqual(1240, Variable<IntVariable>(status, "score").Value);
                Assert.AreEqual(96, Variable<IntVariable>(status, "moves").Value);
                Assert.AreEqual("5:12", Variable<StringVariable>(status, "time").Value);
            });
        }

        private static Model.Stats.DailyRecord Record()
        {
            return new Model.Stats.DailyRecord { DateKey = "2026-11-24", Won = true, Score = 1240, MoveCount = 96, ElapsedSeconds = 312f };
        }

        /// <summary>Runs on a copy under an inactive host: localize events are ExecuteAlways and would start loading tables once enabled.</summary>
        private static void WithInstance(string prefabPath, System.Action<GameObject> body)
        {
            var host = new GameObject("host");
            host.SetActive(false);
            try
            {
                body(Object.Instantiate(UiPrefabRules.Load(prefabPath), host.transform));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        private static T Bound<T>(SerializedObject view, string field) where T : Object
        {
            var property = view.FindProperty(field);
            Assert.IsNotNull(property, $"{view.targetObject.GetType().Name} has no field {field}");
            Assert.IsNotNull(property.objectReferenceValue, $"{field} is not bound");
            return (T)property.objectReferenceValue;
        }

        private static T Variable<T>(LocalizeStringEvent localizer, string name) where T : class, IVariable
        {
            Assert.IsTrue(localizer.StringReference.TryGetValue(name, out var variable), $"{localizer.name} has no variable {name}");
            Assert.IsInstanceOf<T>(variable, $"{localizer.name}.{name}");
            return (T)variable;
        }

        /// <summary>The view's setters only log a warning when a variable is missing or of another type, so the prefab has to be right.</summary>
        private static void AssertVariable<T>(LocalizeStringEvent localizer, string name) where T : class, IVariable
        {
            Variable<T>(localizer, name);
        }

        /// <summary>A static call would pass its own empty argument instead of the localized string.</summary>
        private static void AssertWritesInto(LocalizeStringEvent localizer, TMP_Text text)
        {
            Assert.IsNotNull(text, $"{localizer.name} has no text beside it");
            Assert.AreEqual(1, localizer.OnUpdateString.GetPersistentEventCount(), localizer.name);
            Assert.AreEqual(text, localizer.OnUpdateString.GetPersistentTarget(0), localizer.name);
            Assert.AreEqual("set_text", localizer.OnUpdateString.GetPersistentMethodName(0), localizer.name);

            var mode = new SerializedObject(localizer).FindProperty("m_UpdateString.m_PersistentCalls.m_Calls.Array.data[0].m_Mode");
            Assert.AreEqual((int)UnityEngine.Events.PersistentListenerMode.EventDefined, mode.intValue, localizer.name);
        }

        private static string KeyOf(SerializedObject view, string field)
        {
            var property = view.FindProperty(field);
            Assert.IsNotNull(property, $"{view.targetObject.GetType().Name} has no field {field}");
            return KeyOf(property.FindPropertyRelative("m_TableReference.m_TableCollectionName").stringValue,
                property.FindPropertyRelative("m_TableEntryReference.m_KeyId").longValue, field);
        }

        private static string KeyOf(LocalizedString reference)
        {
            var table = reference.TableReference;
            string collection = table.ReferenceType == TableReference.Type.Guid ? $"GUID:{table.TableCollectionNameGuid:N}" : table.TableCollectionName;
            return KeyOf(collection, reference.TableEntryReference.KeyId, reference.ToString());
        }

        /// <summary>Resolves a reference stored by id (a reference by name has id 0) against the UI table, which every Lobby string lives in.</summary>
        private static string KeyOf(string collection, long keyId, string label)
        {
            var shared = AssetDatabase.LoadAssetAtPath<StringTable>("Assets/Localization/Tables/UI_en.asset").SharedData;
            CollectionAssert.Contains(new[] { shared.TableCollectionName, $"GUID:{shared.TableCollectionNameGuid:N}" }, collection, $"{label} is not in the UI table");

            var entry = shared.GetEntry(keyId);
            Assert.IsNotNull(entry, $"{label} has no key in the UI table (id {keyId})");
            return entry.Key;
        }
    }
}
