using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>Rules every rebuilt panel follows: one sheet, no legacy art, readable text, kit buttons, localized labels.</summary>
    [TestFixture]
    public class PanelPrefabTests
    {
        private const string Panels = "Assets/Prefabs/UI/Panels/";
        private const string Buttons = "Assets/Prefabs/UI/Button/";
        private const string ButtonPrimary = Buttons + "Button Primary.prefab";
        private const string ButtonSecondary = Buttons + "Button Secondary.prefab";
        private const string ButtonSecondaryTall = Buttons + "Button Secondary Tall.prefab";
        private const string PausePanel = Panels + "PausePanel.prefab";
        private const string WinPanel = Panels + "WinPanel.prefab";
        private const string StuckPanel = Panels + "StuckPanel.prefab";
        private const string StatsPanel = Panels + "StatsPanel.prefab";
        private const string DailyResultsPanel = "Assets/Prefabs/UI/DailyResultsPanel.prefab";
        private const string CodeInputPanel = "Assets/Prefabs/UI/CodeInputPanel.prefab";
        private const string SettingPanel = "Assets/Prefabs/UI/SettingPanel.prefab";
        private const string SkinTile = "Assets/Prefabs/Skin/SkinTile.prefab";
        private const string SkinPanel = Panels + "SkinPanel.prefab";
        private const string AchievementPanel = "Assets/Prefabs/UI/Achievement/AchievementPanel.prefab";
        private const string AchievementItem = "Assets/Prefabs/UI/Achievement/AchievementItem.prefab";
        private const string QuitConfirmView = "Assets/Prefabs/UI/QuitConfirmView.prefab";
        private const string SharedDealPrompt = "Assets/Prefabs/UI/SharedDealPrompt.prefab";
        private const string ConsentDialog = "Assets/Prefabs/UI/ConsentDialog.prefab";
        private const string SheetTall = UiPrefabRules.Kit + "Sheet Tall.prefab";
        private const string IngameShell = "Assets/Prefabs/InGame/IngameShell.prefab";
        private const string LicenseEntryRow = "Assets/Prefabs/UI/LicenseEntryRow.prefab";
        private const string SheetHeader = UiPrefabRules.Kit + "SheetHeader.prefab";
        private const string Tables = "Assets/Localization/Tables/";

        /// <summary>Width of a sheet's content on a 966-wide canvas (the narrowest a sheet has been laid out on): 80 of margin and 60 of padding on each side.</summary>
        private const float NarrowContentWidth = 966f - (2f * 80f) - (2f * 60f);

        private static readonly string[] PanelPaths =
        {
            PausePanel,
            WinPanel,
            StuckPanel,
            StatsPanel,
            DailyResultsPanel,
            CodeInputPanel,
            SettingPanel,
            SkinPanel,
            AchievementPanel,
            QuitConfirmView,
            SharedDealPrompt,
            ConsentDialog,
        };

        /// <summary>Rows a panel instantiates at runtime; they are in no panel prefab, so the look rules need them named.</summary>
        private static readonly string[] PartPaths =
        {
            AchievementItem,
            LicenseEntryRow,
            SkinTile,
            "Assets/Prefabs/Lobby/Grid Cell Item.prefab",
            "Assets/Prefabs/Lobby/DailyTile.prefab",
            UiPrefabRules.Kit + "Bar.prefab",
            UiPrefabRules.Kit + "Bar Bottom.prefab",
            UiPrefabRules.Kit + "CheckRow.prefab",
            Buttons + "Button Text.prefab",
        };

        /// <summary>Sheets you read: full height, scrolling body, closed with the header's X.</summary>
        private static readonly string[] TallPanelPaths =
        {
            StatsPanel,
            SettingPanel,
            AchievementPanel,
        };

        private static readonly string[] ButtonSources =
        {
            ButtonPrimary,
            ButtonSecondary,
            UiPrefabRules.Kit + "IconButton.prefab",
            UiPrefabRules.Kit + "ListRow Nav.prefab",
            "Assets/Prefabs/Skin/SkinTile.prefab",
        };

        [TestCaseSource(nameof(PanelPaths))]
        public void Panel_ContainsASheet(string path)
        {
            var parts = UiPrefabRules.Load(path).GetComponentsInChildren<Transform>(true);

            Assert.IsTrue(parts.Any(part => UiPrefabRules.ComesFrom(part.gameObject, UiPrefabRules.Kit + "Sheet.prefab")), path);
        }

        [TestCaseSource(nameof(PanelPaths))]
        public void Panel_HasNoLegacyLook(string path)
        {
            UiPrefabRules.AssertNoLegacyLook(UiPrefabRules.Load(path), path);
        }

        [TestCaseSource(nameof(PanelPaths))]
        public void Panel_TextIsAtLeast30(string path)
        {
            UiPrefabRules.AssertTextIsAtLeast30(UiPrefabRules.Load(path), path);
        }

        [TestCaseSource(nameof(PanelPaths))]
        public void Panel_ButtonsComeFromKit(string path)
        {
            AssertButtonsComeFromKit(UiPrefabRules.Load(path), path);
        }

        [TestCaseSource(nameof(PartPaths))]
        public void Part_FollowsTheLookRules(string path)
        {
            UiPrefabRules.AssertNoLegacyLook(UiPrefabRules.Load(path), path);
            UiPrefabRules.AssertTextIsAtLeast30(UiPrefabRules.Load(path), path);
        }

        [TestCaseSource(nameof(PanelPaths))]
        public void Panel_HasNoBrokenUiReferences(string path)
        {
            CollectionAssert.IsEmpty(UiPrefabRules.BrokenUiReferences(UiPrefabRules.Load(path)), path);
        }

        [TestCaseSource(nameof(PartPaths))]
        [TestCase(UiPrefabRules.Kit + "ScrollBody.prefab")]
        [TestCase(IngameShell)]
        public void Part_HasNoBrokenUiReferences(string path)
        {
            CollectionAssert.IsEmpty(UiPrefabRules.BrokenUiReferences(UiPrefabRules.Load(path)), path);
        }

        [TestCaseSource(nameof(PanelPaths))]
        [TestCaseSource(nameof(PartPaths))]
        public void Prefab_HasNoBareCanvasRenderer(string path)
        {
            CollectionAssert.IsEmpty(UiPrefabRules.BareCanvasRenderers(UiPrefabRules.Load(path)), path);
        }

        /// <summary>A row in the achievement list has nothing to tap; a graphic that takes raycasts only blocks the list's own drag handling.</summary>
        [Test]
        public void AchievementItem_TakesNoTaps()
        {
            var raycastable = UiPrefabRules.Load(AchievementItem).GetComponentsInChildren<Graphic>(true).Where(graphic => graphic.raycastTarget).Select(graphic => graphic.name);
            CollectionAssert.IsEmpty(raycastable);
        }

        /// <summary>
        /// The user id takes whatever the version text leaves, so a 32-character id fits beside it; the copy button keeps
        /// the 96 hit area it had before the restyle.
        /// </summary>
        [Test]
        public void Settings_FooterGivesTheUserIdTheRoomLeft()
        {
            var view = new SerializedObject(UiPrefabRules.Load(SettingPanel).GetComponentsInChildren<MonoBehaviour>(true).Single(part => part.GetType().Name == "SettingPanelView"));
            var userId = (TMP_Text)view.FindProperty("userIdText").objectReferenceValue;
            var copy = (Button)view.FindProperty("copyUserIdButton").objectReferenceValue;
            var footer = userId.transform.parent;
            Assert.AreEqual(footer, copy.transform.parent, "the id and its copy button share one row");

            var row = footer.GetComponent<HorizontalLayoutGroup>();
            Assert.IsNotNull(row, "fixed offsets cannot follow the version text's width");
            Assert.IsTrue(row.childControlWidth);
            Assert.IsTrue(row.childControlHeight);
            Assert.Greater(userId.GetComponent<LayoutElement>()?.flexibleWidth ?? 0f, 0f, "the id does not take the room left");
            Assert.AreEqual(TextWrappingModes.NoWrap, userId.textWrappingMode);

            var hit = copy.GetComponent<LayoutElement>();
            Assert.IsNotNull(hit, "the copy button's size is not pinned");
            Assert.GreaterOrEqual(hit.minWidth, 96f);
            Assert.GreaterOrEqual(hit.minHeight, 96f);
        }

        /// <summary>BackButtonLayer registers when enabled, so one on an always-active object would swallow Back for good.</summary>
        [TestCaseSource(nameof(PanelPaths))]
        public void Panel_BackLayersSitOnWhatIsSwitchedOff(string path)
        {
            foreach (var layer in UiPrefabRules.Load(path).GetComponentsInChildren<Component.EventSystem.BackButtonLayer>(true))
                Assert.IsTrue(IsSwitchedOff(layer.transform), $"{path}: the layer on {layer.name} is active while the panel is closed");
        }

        [TestCase(PausePanel, "toGameButton", "button.back_to_game")]
        [TestCase(PausePanel, "restartButton", "button.restart")]
        [TestCase(PausePanel, "newGameButton", "button.new_game")]
        [TestCase(PausePanel, "playWithCodeButton", "button.play_with_code")]
        [TestCase(PausePanel, "lobbyButton", "button.go_to_lobby")]
        [TestCase(StuckPanel, "undoButton", "button.undo")]
        [TestCase(StuckPanel, "restartButton", "button.restart")]
        [TestCase(StuckPanel, "newGameButton", "button.new_game")]
        [TestCase(StuckPanel, "autoCompleteButton", "button.auto_complete")]
        [TestCase(WinPanel, "lobbyButton", "button.lobby")]
        [TestCase(WinPanel, "copyButton", "button.copy")]
        [TestCase(WinPanel, "twitterButton", "button.twitter")]
        [TestCase(DailyResultsPanel, "copyButton", "button.copy")]
        [TestCase(DailyResultsPanel, "twitterButton", "button.twitter")]
        [TestCase(DailyResultsPanel, "lobbyButton", "button.close")]
        [TestCase(CodeInputPanel, "playButton", "button.play")]
        [TestCase(QuitConfirmView, "confirmButton", "button.quit")]
        [TestCase(QuitConfirmView, "cancelButton", "button.cancel")]
        [TestCase(SharedDealPrompt, "continueButton", "button.continue_saved")]
        [TestCase(SharedDealPrompt, "startNewButton", "button.start_new")]
        public void ButtonField_IsTheButtonWithItsLabel(string path, string field, string expectedKey)
        {
            Button button = null;
            foreach (var behaviour in UiPrefabRules.Load(path).GetComponentsInChildren<MonoBehaviour>(true))
            {
                var property = new SerializedObject(behaviour).FindProperty(field);
                if ((property != null) && (property.objectReferenceValue is Button bound)) button = bound;
            }

            Assert.IsNotNull(button, $"{path}: no view binds {field}");
            long keyId = button.GetComponentInChildren<LocalizeStringEvent>(true).StringReference.TableEntryReference.KeyId;
            Assert.AreEqual(expectedKey, UiTable("en").SharedData.GetEntry(keyId).Key, $"{path}: {field} is bound to {button.name}");
        }

        [TestCaseSource(nameof(PanelPaths))]
        public void Panel_LocalizeEventsHaveOneKeyEach(string path)
        {
            foreach (var text in UiPrefabRules.Load(path).GetComponentsInChildren<Transform>(true))
            {
                var events = text.GetComponents<LocalizeStringEvent>();
                Assert.LessOrEqual(events.Length, 1, $"{path}: {text.name} has {events.Length} LocalizeStringEvents");
                if (events.Length == 1) Assert.IsFalse(events[0].StringReference.IsEmpty, $"{path}: {text.name} has no string key");
            }
        }

        [TestCaseSource(nameof(TallPanelPaths))]
        public void TallPanel_UsesSheetTallAndClosesFromItsHeader(string path)
        {
            var parts = UiPrefabRules.Load(path).GetComponentsInChildren<Transform>(true);
            var sheet = parts.FirstOrDefault(part => UiPrefabRules.ComesFrom(part.gameObject, SheetTall));
            Assert.IsNotNull(sheet, $"{path}: no Sheet Tall");

            var close = sheet.Find("Safe/Card/Content/Header/Close");
            Assert.IsNotNull(close, $"{path}: no header close button");
            Assert.IsTrue(IsCloseWired(UiPrefabRules.Load(path), close.GetComponent<Button>()), $"{path}: the header close button does nothing");
        }

        /// <summary>Nothing left inline under the in-game panel canvas escapes the look rules.</summary>
        [Test]
        public void IngameShell_PanelsHaveNoLegacyLook()
        {
            var canvas = UiPrefabRules.Load(IngameShell).transform.Find("PanelCanvas").gameObject;

            UiPrefabRules.AssertNoLegacyLook(canvas, IngameShell);
            UiPrefabRules.AssertTextIsAtLeast30(canvas, IngameShell);
            AssertButtonsComeFromKit(canvas, IngameShell);
        }

        [Test]
        public void IngameShell_PanelCanvasMatchesWidth()
        {
            var canvas = UiPrefabRules.Load(IngameShell).transform.Find("PanelCanvas");
            Assert.IsNotNull(canvas, "PanelCanvas not found");

            Assert.AreEqual(0f, canvas.GetComponent<CanvasScaler>().matchWidthOrHeight);
        }

        [Test]
        public void PausePanel_HasFiveKitButtons()
        {
            var buttons = UiPrefabRules.Load(PausePanel).GetComponentsInChildren<Button>(true);

            Assert.AreEqual(5, buttons.Length);
            Assert.AreEqual(1, buttons.Count(button => UiPrefabRules.ComesFrom(button.gameObject, ButtonPrimary)));
            Assert.AreEqual(4, buttons.Count(button => UiPrefabRules.ComesFrom(button.gameObject, ButtonSecondaryTall)));
        }

        /// <summary>The share text carries the code, so the code row only shows it; copying is the share buttons' job.</summary>
        [Test]
        public void WinPanel_ShowsTheCodeAsText()
        {
            var root = UiPrefabRules.Load(WinPanel);

            var view = new SerializedObject(root.GetComponent<Scene.Ingame.View.WinPanelView>());
            var codeRow = (GameObject)view.FindProperty("codeRow").objectReferenceValue;
            Assert.IsNotNull(codeRow, "codeRow is not bound");
            Assert.IsTrue(UiPrefabRules.ComesFrom(codeRow, UiPrefabRules.Kit + "Row.prefab"));
            Assert.IsEmpty(codeRow.GetComponentsInChildren<Selectable>(true), "the code row takes no taps");
        }

        /// <summary>A particle system sorts by itself and ended up raining over the buttons.</summary>
        [TestCaseSource(nameof(PanelPaths))]
        public void Panel_HasNoParticles(string path)
        {
            Assert.IsEmpty(UiPrefabRules.Load(path).GetComponentsInChildren<ParticleSystem>(true), path);
        }

        /// <summary>The win panel's share buttons look like the Daily result's: Copy is the primary button, X a secondary one.</summary>
        [TestCase("copyButton", ButtonPrimary)]
        [TestCase("twitterButton", ButtonSecondary)]
        public void WinPanel_ShareButtonsAreTheDailyKinds(string field, string kind)
        {
            var win = (Button)new SerializedObject(UiPrefabRules.Load(WinPanel).GetComponent<Scene.Ingame.View.WinPanelView>()).FindProperty(field).objectReferenceValue;
            var daily = (Button)new SerializedObject(UiPrefabRules.Load(DailyResultsPanel).GetComponent<Scene.Ingame.View.DailyWinPanelView>()).FindProperty(field).objectReferenceValue;

            Assert.IsTrue(UiPrefabRules.ComesFrom(daily.gameObject, kind), $"Daily's {field} is no longer {kind}");
            Assert.IsTrue(UiPrefabRules.ComesFrom(win.gameObject, kind), $"the win panel's {field} is not {kind}");
        }

        [Test]
        public void StuckPanel_PromptShowsWithoutTheStuckButtons()
        {
            var root = UiPrefabRules.Load(StuckPanel);
            var view = new SerializedObject(root.GetComponent<Scene.Ingame.View.StuckPanelView>());
            var stuckContent = (GameObject)view.FindProperty("stuckContent").objectReferenceValue;
            var prompt = (GameObject)view.FindProperty("autoCompletePanel").objectReferenceValue;

            Assert.IsNotNull(stuckContent, "stuckContent must be bound, or the prompt shows on top of the stuck buttons");
            Assert.IsNotNull(prompt);
            Assert.IsFalse(prompt.transform.IsChildOf(stuckContent.transform), "hiding the stuck content must not hide the prompt");
            Assert.IsFalse(stuckContent.transform.IsChildOf(prompt.transform));
            Assert.IsTrue(stuckContent.activeSelf);
            Assert.IsFalse(prompt.activeSelf);
            foreach (var field in new[] { "undoButton", "restartButton", "newGameButton" })
            {
                var button = (Button)view.FindProperty(field).objectReferenceValue;
                Assert.IsTrue(button.transform.IsChildOf(stuckContent.transform), field);
            }
        }

        /// <summary>The first-run consent sheet is built from the kit; the view's fields point at the parts the design names.</summary>
        [Test]
        public void Consent_IsBuiltFromTheKit()
        {
            var root = UiPrefabRules.Load(ConsentDialog);
            var canvas = root.GetComponent<Canvas>();
            Assert.AreEqual(200, canvas.sortingOrder, "above the Login canvas");
            var scaler = root.GetComponent<CanvasScaler>();
            Assert.AreEqual(new Vector2(1080f, 1920f), scaler.referenceResolution);
            Assert.AreEqual(0f, scaler.matchWidthOrHeight, "sheets are laid out on a width-matched canvas");
            Assert.IsNotNull(root.GetComponent<CanvasGroup>());
            Assert.IsTrue(root.GetComponents<MonoBehaviour>().Any(part => part.GetType().Name == "DontDestroy"), "no DontDestroy");

            var view = new SerializedObject(root.GetComponents<MonoBehaviour>().Single(part => part.GetType().Name == "ConsentDialogView"));
            var panel = (GameObject)view.FindProperty("panel").objectReferenceValue;
            Assert.IsNotNull(panel, "panel is not bound");
            Assert.IsTrue(panel.GetComponentsInChildren<Transform>(true).Any(part => UiPrefabRules.ComesFrom(part.gameObject, UiPrefabRules.Kit + "Sheet.prefab")), "the panel holds no kit sheet");

            var header = panel.GetComponentsInChildren<Transform>(true).Single(part => part.name == "Header");
            Assert.IsTrue(UiPrefabRules.ComesFrom(header.gameObject, UiPrefabRules.Kit + "SheetHeader.prefab"), "the header is not a SheetHeader");
            Assert.AreEqual("consent.title", KeyOf(header.Find("Title")));
            Assert.IsFalse(header.Find("Close").gameObject.activeSelf, "the player must accept or decline, not close");
            Assert.IsTrue(panel.GetComponentsInChildren<TMP_Text>(true).Any(text => KeyOf(text.transform, false) == "consent.body"), "no body text");

            var language = panel.GetComponentsInChildren<TMP_Dropdown>(true);
            Assert.AreEqual(1, language.Length, "one language dropdown");
            Assert.IsTrue(UiPrefabRules.ComesFrom(PrefabUtility.GetNearestPrefabInstanceRoot(language[0].transform.parent.gameObject) ?? language[0].gameObject, UiPrefabRules.Kit + "Row.prefab"), "the dropdown is not in a kit Row");

            foreach (var (field, key) in new[] { ("tosToggle", "consent.tos"), ("privacyToggle", "consent.privacy"), ("ageToggle", "consent.age") })
            {
                var toggle = (Toggle)view.FindProperty(field).objectReferenceValue;
                Assert.IsNotNull(toggle, $"{field} is not bound");
                Assert.IsTrue(UiPrefabRules.ComesFrom(toggle.gameObject, UiPrefabRules.Kit + "CheckRow.prefab"), $"{field} is not a CheckRow");
                Assert.AreEqual(key, KeyOf(toggle.transform.Find("Label")), field);
            }

            var accept = (Button)view.FindProperty("acceptButton").objectReferenceValue;
            Assert.IsTrue(UiPrefabRules.ComesFrom(accept.gameObject, ButtonPrimary), "accept is not Button Primary");
            Assert.AreEqual("consent.accept", KeyOf(accept.transform));
            Assert.GreaterOrEqual(accept.colors.normalColor.a - accept.colors.disabledColor.a, 0.4f, "an off accept button would look on");

            var decline = (Button)view.FindProperty("declineButton").objectReferenceValue;
            Assert.IsTrue(UiPrefabRules.ComesFrom(decline.gameObject, Buttons + "Button Text.prefab"), "decline is not Button Text");
            Assert.AreEqual("consent.decline", KeyOf(decline.transform));

            var privacy = (Button)view.FindProperty("viewPrivacyButton").objectReferenceValue;
            Assert.IsTrue(UiPrefabRules.ComesFrom(privacy.gameObject, UiPrefabRules.Kit + "ListRow Nav.prefab"), "view privacy is not a ListRow Nav");
            Assert.AreEqual("consent.view_privacy", KeyOf(privacy.transform));
        }

        /// <summary>The key of the first keyed text under t, resolved by id (null when none).</summary>
        private static string KeyOf(Transform t, bool required = true)
        {
            foreach (var localized in t.GetComponentsInChildren<LocalizeStringEvent>(true))
            {
                if (localized.StringReference.IsEmpty) continue;
                var entry = UiTable("en").SharedData.GetEntry(localized.StringReference.TableEntryReference.KeyId);
                if (entry != null) return entry.Key;
            }

            if (required) Assert.Fail($"{t.name} has no keyed text");
            return null;
        }

        /// <summary>The emblem on the win and pause sheets is the app's mark, not the app icon tile.</summary>
        [TestCase(WinPanel)]
        [TestCase(PausePanel)]
        public void WinAndPause_ShowTheBrandMark(string path)
        {
            var icon = UiPrefabRules.Load(path).transform.Find("Sheet/Safe/Card/Content/Icon");
            Assert.IsNotNull(icon, $"{path} has no Sheet/Safe/Card/Content/Icon");
            var image = icon.GetComponent<Image>();
            Assert.AreEqual("brand_mark", image.sprite.name);
            Assert.IsTrue(image.preserveAspect);
        }

        [Test]
        public void StatsPanel_ShowsWinRateAsTheAccentHero()
        {
            var view = new SerializedObject(UiPrefabRules.Load(StatsPanel).GetComponent<Scene.Ingame.View.StatsPanelView>());
            var winRate = (TMP_Text)view.FindProperty("winRateText").objectReferenceValue;

            Assert.AreEqual(92f, winRate.fontSize);
            Assert.AreEqual(FontStyles.Bold, winRate.fontStyle);
            Assert.AreEqual(UiTokens.Accent, (Color32)winRate.color);
        }

        [Test]
        public void IngameShell_HasNoInlineDailyWinPanel()
        {
            var shell = UiPrefabRules.Load(IngameShell);
            Assert.IsFalse(shell.GetComponentsInChildren<Transform>(true).Any(part => part.name == "DailyWinPanel"));

            var view = DailyViewOf(shell);
            Assert.IsNotNull(view, "IngameShellView.dailyWinPanelView is not bound");
            Assert.IsTrue(UiPrefabRules.ComesFrom(view.gameObject, DailyResultsPanel));
        }

        [Test]
        public void DailyResult_ThirdButtonSaysCloseInThePrefabAndLobbyInGame()
        {
            Assert.AreEqual(("button.close", "ui_close"), ThirdButtonOf(UiPrefabRules.Load(DailyResultsPanel).GetComponent<Scene.Ingame.View.DailyWinPanelView>()));
            Assert.AreEqual(("button.lobby", "ui_home"), ThirdButtonOf(DailyViewOf(UiPrefabRules.Load(IngameShell))));
        }

        /// <summary>Back does what the third button does in each place: it closes the result in the Lobby and leaves for the Lobby in-game.</summary>
        [Test]
        public void DailyResult_BackClosesInThePrefabAndLeavesForTheLobbyInGame()
        {
            var prefabLayer = UiPrefabRules.Load(DailyResultsPanel).GetComponent<Component.EventSystem.BackButtonLayer>();
            Assert.IsNotNull(prefabLayer, "the layer must sit on the object that is switched on and off");
            Assert.AreEqual(1, prefabLayer.OnBack.GetPersistentEventCount());
            Assert.AreEqual("Hide", prefabLayer.OnBack.GetPersistentMethodName(0));

            var ingameView = DailyViewOf(UiPrefabRules.Load(IngameShell));
            var ingameLayer = ingameView.GetComponent<Component.EventSystem.BackButtonLayer>();
            Assert.AreEqual(1, ingameLayer.OnBack.GetPersistentEventCount());
            Assert.AreEqual("TriggerLobby", ingameLayer.OnBack.GetPersistentMethodName(0));
            Assert.AreEqual(ingameView, ingameLayer.OnBack.GetPersistentTarget(0));
        }

        [Test]
        public void IngameShell_NoObjectHasTwoLocalizeEvents()
        {
            foreach (var part in UiPrefabRules.Load(IngameShell).GetComponentsInChildren<Transform>(true))
                Assert.LessOrEqual(part.GetComponents<LocalizeStringEvent>().Length, 1, part.name);
        }

        [Test]
        public void CodeInput_FieldIsRestyledAndStillWired()
        {
            var root = UiPrefabRules.Load(CodeInputPanel);
            Assert.IsNull(root.GetComponent<Image>(), "the sheet's scrim dims the screen, not the root");

            var view = new SerializedObject(root.GetComponent<Component.CodeInput.CodeInputView>());
            var field = (TMP_InputField)view.FindProperty("codeInput").objectReferenceValue;
            Assert.IsNotNull(field.textViewport);
            Assert.AreEqual(44f, field.textComponent.fontSize);
            Assert.AreEqual(new Color32(255, 255, 255, 255), (Color32)field.textComponent.color);
            Assert.AreEqual(FontStyles.Normal, ((TMP_Text)field.placeholder).fontStyle);
            Assert.AreEqual(new Color32(255, 255, 255, 87), (Color32)field.placeholder.color);
            Assert.AreEqual(new Color32(0, 0, 0, 71), (Color32)field.GetComponent<Image>().color);

            var error = (TMP_Text)view.FindProperty("errorText").objectReferenceValue;
            Assert.AreEqual(33f, error.fontSize);
            Assert.AreEqual(new Color32(255, 102, 102, 255), (Color32)error.color);

            var close = (Button)view.FindProperty("closeButton").objectReferenceValue;
            Assert.IsTrue(UiPrefabRules.ComesFrom(close.gameObject, UiPrefabRules.Kit + "SheetHeader.prefab"), "the header X closes the sheet");
        }

        [TestCase("Body", "Component.Settings.SettingPanelView")]
        [TestCase("LicensesPanel", "Component.Settings.LicensesPanelView")]
        public void SettingPanel_HasTwoTallSheetsClosedFromTheirHeaders(string child, string viewType)
        {
            var root = UiPrefabRules.Load(SettingPanel);
            var parts = root.transform.Find(child).GetComponentsInChildren<Transform>(true);
            Assert.IsTrue(parts.Any(part => UiPrefabRules.ComesFrom(part.gameObject, SheetTall)), $"{child}: no Sheet Tall");

            var view = root.GetComponentsInChildren<MonoBehaviour>(true).Single(behaviour => behaviour.GetType().FullName == viewType);
            var close = (Button)new SerializedObject(view).FindProperty("closeButton").objectReferenceValue;
            Assert.IsTrue(close.transform.IsChildOf(root.transform.Find(child)), $"{child}: the close button belongs to another sheet");
            Assert.IsTrue(UiPrefabRules.ComesFrom(close.gameObject, UiPrefabRules.Kit + "SheetHeader.prefab"), $"{child}: the header X closes the sheet");
        }

        /// <summary>Views deriving from ComponentBase are found by type name: this assembly does not reference Core.</summary>
        private static MonoBehaviour ViewOf(GameObject root, string typeName)
            => root.GetComponentsInChildren<MonoBehaviour>(true).Single(behaviour => behaviour.GetType().FullName == typeName);

        [Test]
        public void SkinPanel_GridIsThreeFixedColumns()
        {
            var grid = UiPrefabRules.Load(SkinPanel).GetComponentInChildren<GridLayoutGroup>(true);

            Assert.AreEqual(GridLayoutGroup.Constraint.FixedColumnCount, grid.constraint);
            Assert.AreEqual(3, grid.constraintCount);
            var rowWidth = (3f * grid.cellSize.x) + (2f * grid.spacing.x);
            Assert.LessOrEqual(rowWidth, NarrowContentWidth, "three tiles fit the narrowest sheet");
        }

        [Test]
        public void SkinPanel_HugsItsTilesAndScrollsPastTheCap()
        {
            var root = UiPrefabRules.Load(SkinPanel);
            var scroll = root.GetComponentInChildren<ScrollRect>(true);

            Assert.IsFalse(root.GetComponentsInChildren<Transform>(true).Any(part => UiPrefabRules.ComesFrom(part.gameObject, SheetTall)), "a tall sheet fills the screen whatever it holds");
            Assert.IsNotNull(scroll.GetComponent<Component.Core.ScrollHeightCap>());
        }

        [Test]
        public void SkinPanel_ViewSitsOnAnActiveObjectAndTogglesAChild()
        {
            var root = UiPrefabRules.Load(SkinPanel);
            var view = new SerializedObject(ViewOf(root, "Component.Skin.SkinPanelView"));
            var body = (GameObject)view.FindProperty("panel").objectReferenceValue;

            Assert.IsTrue(root.activeSelf, "injection runs in Awake, so the view must be awake before the first Show");
            Assert.AreNotSame(root, body);
            Assert.IsFalse(body.activeSelf);
            Assert.IsNotNull(view.FindProperty("closeButton").objectReferenceValue);
            Assert.IsNotNull(view.FindProperty("skinSelectView").objectReferenceValue);
        }

        [Test]
        public void SettingPanel_SkinRowOpensTheSkinPanel()
        {
            var root = UiPrefabRules.Load(SettingPanel);
            var view = new SerializedObject(ViewOf(root, "Component.Settings.SettingPanelView"));

            Assert.IsNotNull(view.FindProperty("skinButton").objectReferenceValue);
            Assert.IsNotNull(view.FindProperty("currentSkinThumbnail").objectReferenceValue);
            var panel = (MonoBehaviour)view.FindProperty("skinPanelView").objectReferenceValue;
            Assert.IsTrue(UiPrefabRules.ComesFrom(panel.gameObject, SkinPanel));
        }

        [Test]
        public void SettingPanel_TableRowIsHidden()
        {
            var row = UiPrefabRules.Load(SettingPanel).GetComponentInChildren<Component.Table.TableThemeSelectView>(true);

            Assert.IsFalse(row.gameObject.activeSelf);
        }

        [Test]
        public void SkinTile_ShowsALocalizedName()
        {
            var view = new SerializedObject(UiPrefabRules.Load(SkinTile).GetComponent<Component.Skin.SkinTileView>());

            Assert.IsNotNull(view.FindProperty("nameLocalizer").objectReferenceValue);
        }

        [Test]
        public void SkinTile_SelectionIsAccent()
        {
            var frame = UiPrefabRules.Load(SkinTile).transform.Find("SelectedFrame").GetComponent<Image>();

            Assert.AreEqual("ui_line_r36", frame.sprite.name);
            Assert.AreEqual(UiTokens.Accent, (Color32)frame.color);
        }

        [Test]
        public void AchievementItem_FollowsTheSpec()
        {
            var root = UiPrefabRules.Load(AchievementItem);
            var view = new SerializedObject(root.GetComponent<Component.Achievement.AchievementItemView>());

            Assert.AreEqual(228f, root.GetComponent<LayoutElement>().preferredHeight);
            Assert.AreEqual(38f, ((LocalizeStringEvent)view.FindProperty("titleLocalizer").objectReferenceValue).GetComponent<TMP_Text>().fontSize);
            Assert.AreEqual(33f, ((LocalizeStringEvent)view.FindProperty("descriptionLocalizer").objectReferenceValue).GetComponent<TMP_Text>().fontSize);
            Assert.AreEqual(30f, ((TMP_Text)view.FindProperty("progressText").objectReferenceValue).fontSize);

            var bar = (Slider)view.FindProperty("progressBar").objectReferenceValue;
            Assert.AreEqual(UiTokens.Accent, (Color32)bar.fillRect.GetComponent<Image>().color);
            Assert.IsFalse(bar.interactable, "the bar only shows progress");

            var cover = (GameObject)view.FindProperty("lockedOverlay").objectReferenceValue;
            Assert.AreEqual(new Color32(3, 12, 10, 153), (Color32)cover.GetComponent<Image>().color);

            var badge = ((GameObject)view.FindProperty("unlockedBadge").objectReferenceValue).GetComponent<Image>();
            Assert.AreEqual("ui_check_circle", badge.sprite.name);
            Assert.AreEqual(UiTokens.Accent, (Color32)badge.color);
        }

        [Test]
        public void IngameShell_ToastAndLoadingUseTokens()
        {
            var shell = UiPrefabRules.Load(IngameShell);

            var toast = shell.GetComponentInChildren<Scene.Ingame.View.ToastView>(true).transform;
            var toastFill = toast.Find("Background").GetComponent<Image>();
            Assert.AreEqual(new Color32(20, 49, 41, 240), (Color32)toastFill.color);
            Assert.AreEqual("ui_fill_r72", toastFill.sprite.name);
            Assert.AreEqual(36f, toast.GetComponentInChildren<TMP_Text>(true).fontSize);

            var overlay = shell.GetComponentsInChildren<Transform>(true).Single(part => part.name == "DealLoadingOverlay");
            Assert.AreEqual(UiTokens.Scrim, (Color32)overlay.GetComponent<Image>().color);
        }

        /// <summary>With ellipsis, TextMeshPro drops a line taller than its box, and the row's text simply vanishes.</summary>
        [Test]
        public void AchievementItem_EllipsisTextHasRoomForItsLine()
        {
            foreach (var text in UiPrefabRules.Load(AchievementItem).GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.overflowMode != TextOverflowModes.Ellipsis) continue;

                float lineHeight = (text.font.faceInfo.lineHeight / text.font.faceInfo.pointSize) * text.fontSize;
                Assert.GreaterOrEqual(((RectTransform)text.transform).rect.height, lineHeight, text.name);
            }
        }

        /// <summary>Every achievement description, in both languages, reads in full inside its box on the narrow Lobby canvas.</summary>
        [TestCase("en")]
        [TestCase("ko")]
        public void AchievementItem_DescriptionsFitTheirBoxOnTheNarrowCanvas(string locale)
        {
            var row = Object.Instantiate(UiPrefabRules.Load(AchievementItem));
            try
            {
                ((RectTransform)row.transform).sizeDelta = new Vector2(NarrowContentWidth, ((RectTransform)row.transform).sizeDelta.y);
                var view = new SerializedObject(row.GetComponent<Component.Achievement.AchievementItemView>());
                var description = ((LocalizeStringEvent)view.FindProperty("descriptionLocalizer").objectReferenceValue).GetComponent<TMP_Text>();
                var box = ((RectTransform)description.transform).rect;

                var table = AssetDatabase.LoadAssetAtPath<StringTable>($"{Tables}Achievements_{locale}.asset");
                foreach (var entry in table.SharedData.Entries.Where(entry => entry.Key.EndsWith(".description")))
                {
                    string text = table.GetEntry(entry.Id).Value;
                    Vector2 needed = description.GetPreferredValues(text, box.width, 0f);
                    Assert.LessOrEqual(needed.x, box.width + 0.5f, $"{entry.Key} is too wide: \"{text}\"");
                    Assert.LessOrEqual(needed.y, box.height + 0.5f, $"{entry.Key} is too tall: \"{text}\"");
                }
            }
            finally
            {
                Object.DestroyImmediate(row);
            }
        }

        /// <summary>A long sheet title shrinks instead of running across the close button; at its smallest size every title in use fits the narrow canvas.</summary>
        [Test]
        public void SheetHeader_TitleShrinksInsteadOfCrossingTheClose()
        {
            var header = Object.Instantiate(UiPrefabRules.Load(SheetHeader));
            try
            {
                ((RectTransform)header.transform).sizeDelta = new Vector2(NarrowContentWidth, ((RectTransform)header.transform).sizeDelta.y);
                var title = header.transform.Find("Title").GetComponent<TMP_Text>();
                Assert.IsTrue(title.enableAutoSizing, "the title does not shrink");
                Assert.AreEqual(60f, title.fontSizeMax);
                Assert.GreaterOrEqual(title.fontSizeMin, UiPrefabRules.MinTextSize);

                float room = ((RectTransform)title.transform).rect.width;
                title.enableAutoSizing = false;
                title.fontSize = title.fontSizeMin;
                foreach (long keyId in HeaderTitleKeys())
                {
                    foreach (var locale in new[] { "en", "ko" })
                    {
                        string text = UiTable(locale).GetEntry(keyId).Value;
                        Assert.LessOrEqual(title.GetPreferredValues(text).x, room, $"\"{text}\" does not fit beside the close button");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(header);
            }
        }

        private static IEnumerable<long> HeaderTitleKeys()
        {
            foreach (var path in PanelPaths)
            {
                foreach (var part in UiPrefabRules.Load(path).GetComponentsInChildren<LocalizeStringEvent>(true))
                {
                    if ((part.name == "Title") && UiPrefabRules.ComesFrom(part.gameObject, SheetHeader)) yield return part.StringReference.TableEntryReference.KeyId;
                }
            }
        }

        /// <summary>True when the object or one of its parents is saved inactive (a prefab asset has no hierarchy state of its own to ask).</summary>
        private static bool IsSwitchedOff(Transform part)
        {
            for (var current = part; current != null; current = current.parent)
            {
                if (!current.gameObject.activeSelf) return true;
            }

            return false;
        }

        private static StringTable UiTable(string locale)
        {
            return AssetDatabase.LoadAssetAtPath<StringTable>($"{Tables}UI_{locale}.asset");
        }

        /// <summary>True when the button has a persistent call, or a view in the prefab holds it as its closeButton (views subscribe in Awake).</summary>
        private static bool IsCloseWired(GameObject root, Button close)
        {
            if (close.onClick.GetPersistentEventCount() > 0) return true;

            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                var field = new SerializedObject(behaviour).FindProperty("closeButton");
                if ((field != null) && (field.objectReferenceValue == close)) return true;
            }

            return false;
        }

        private static Scene.Ingame.View.DailyWinPanelView DailyViewOf(GameObject shell)
        {
            var shellView = new SerializedObject(shell.GetComponentInChildren<Scene.Ingame.IngameShellView>(true));
            return (Scene.Ingame.View.DailyWinPanelView)shellView.FindProperty("dailyWinPanelView").objectReferenceValue;
        }

        private static (string key, string icon) ThirdButtonOf(Scene.Ingame.View.DailyWinPanelView view)
        {
            var button = (Button)new SerializedObject(view).FindProperty("lobbyButton").objectReferenceValue;
            long keyId = button.GetComponentInChildren<LocalizeStringEvent>(true).StringReference.TableEntryReference.KeyId;

            return (UiTable("en").SharedData.GetEntry(keyId).Key, button.transform.Find("Icon").GetComponent<Image>().sprite.name);
        }

        private static void AssertButtonsComeFromKit(GameObject root, string label)
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                Assert.IsTrue(ButtonSources.Any(source => UiPrefabRules.ComesFrom(button.gameObject, source)), $"{label}: {button.name}");
            }
        }
    }
}
