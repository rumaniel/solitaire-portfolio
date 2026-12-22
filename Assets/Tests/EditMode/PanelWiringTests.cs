using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Records what the panels' Inspector wiring does today, so a restyle cannot silently drop an action.</summary>
    [TestFixture]
    public class PanelWiringTests
    {
        private const string IngameShell = "Assets/Prefabs/InGame/IngameShell.prefab";
        private const string SettingPanel = "Assets/Prefabs/UI/SettingPanel.prefab";
        private const string CodeInputPanel = "Assets/Prefabs/UI/CodeInputPanel.prefab";
        private const string DailyResultsPanel = "Assets/Prefabs/UI/DailyResultsPanel.prefab";
        private const string QuitConfirmView = "Assets/Prefabs/UI/QuitConfirmView.prefab";
        private const string SharedDealPrompt = "Assets/Prefabs/UI/SharedDealPrompt.prefab";
        private const string AchievementPanel = "Assets/Prefabs/UI/Achievement/AchievementPanel.prefab";
        private const string AchievementItem = "Assets/Prefabs/UI/Achievement/AchievementItem.prefab";

        [TestCase(IngameShell, "PanelCanvas",
            "CodeInputView.Hide,DailyReminderPromptView.TriggerLater,DailyWinPanelView.TriggerLobby,IngameShellView.NewGame,IngameShellView.NewGame," +
            "LicensesPanelView.TriggerBack,PausePanelView.TriggerResume,SettingPanelView.TriggerBack," +
            "SkinPanelView.TriggerBack,StatsPanelView.Hide,StatsPanelView.Hide,StuckPanelView.TriggerBack,WinPanelView.TriggerLobby")]
        [TestCase(SettingPanel, "", "LicensesPanelView.TriggerBack,SettingPanelView.TriggerBack,SkinPanelView.TriggerBack")]
        [TestCase(CodeInputPanel, "", "CodeInputView.Hide")]
        [TestCase(QuitConfirmView, "", "QuitConfirmView.Hide")]
        [TestCase(SharedDealPrompt, "", "SharedDealPromptView.Dismiss,SharedDealPromptView.Dismiss")]
        [TestCase(DailyResultsPanel, "", "DailyWinPanelView.Hide")]
        [TestCase(AchievementPanel, "", "AchievementPanelView.Hide")]
        public void PersistentCalls_MatchBaseline(string prefabPath, string scopeChild, string expectedCsv)
        {
            var root = UiPrefabRules.Load(prefabPath);
            var scope = string.IsNullOrEmpty(scopeChild) ? root : FindChild(root, scopeChild);

            Assert.AreEqual(expectedCsv, string.Join(",", UiPrefabRules.PersistentCalls(scope)));
        }

        [TestCase(IngameShell,
            "IngameComponent.klondikeTable,IngameComponent.spiderTable,IngameShellView.cardTableRoot,SettingPanelView.hapticToggle")]
        [TestCase(SettingPanel, "SettingPanelView.hapticToggle")]
        [TestCase(CodeInputPanel, "")]
        [TestCase(DailyResultsPanel, "")]
        [TestCase(QuitConfirmView, "")]
        [TestCase(SharedDealPrompt, "")]
        [TestCase(AchievementPanel, "")]
        [TestCase(AchievementItem, "")]
        public void UnboundReferences_MatchBaseline(string prefabPath, string expectedCsv)
        {
            var root = UiPrefabRules.Load(prefabPath);

            Assert.AreEqual(expectedCsv, string.Join(",", UiPrefabRules.UnboundReferences(root)));
        }

        private static GameObject FindChild(GameObject root, string childName)
        {
            var child = root.transform.Find(childName);
            Assert.IsNotNull(child, $"{root.name} has no child named {childName}");
            return child.gameObject;
        }
    }
}
