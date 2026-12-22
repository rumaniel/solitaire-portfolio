using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Pins the wiring of whole scenes, which no prefab test sees: scene-level bindings, overrides on prefab instances
    /// and the calls they add. Baselines are the scenes as they are; a change must be deliberate.
    /// </summary>
    [TestFixture]
    public class SceneWiringTests
    {
        private const string Lobby = "Assets/Scenes/Lobby.unity";
        private const string Login = "Assets/Scenes/Login.unity";
        private const string Ingame = "Assets/Scenes/Ingame.unity";

        [TestCase(Lobby,
            "AchievementPanelView.Hide,CodeInputView.Hide,DailyWinPanelView.Hide,LicensesPanelView.TriggerBack," +
            "QuitConfirmView.Hide,QuitConfirmView.Show,SettingPanelView.TriggerBack,SharedDealPromptView.Dismiss,SharedDealPromptView.Dismiss," +
            "SkinPanelView.TriggerBack")]
        [TestCase(Login, "LoginComponent.OnClickStart,QuitConfirmView.Hide,QuitConfirmView.Show")]
        [TestCase(Ingame,
            "AudioPlayer.Play,AudioPlayer.Play,CodeInputView.Hide,DailyReminderPromptView.TriggerLater,DailyWinPanelView.TriggerLobby,IngameShellView.Hint," +
            "IngameShellView.NewGame,IngameShellView.NewGame," +
            "IngameShellView.Pause,IngameShellView.Pause,IngameShellView.ShowSettingPanel,IngameShellView.Stats,IngameShellView.Undo," +
            "LicensesPanelView.TriggerBack,PausePanelView.TriggerResume,SettingPanelView.TriggerBack,SkinPanelView.TriggerBack," +
            "StatsPanelView.Hide,StatsPanelView.Hide," +
            "StuckPanelView.TriggerBack,WinCelebrationStage.Skip,WinCelebrationStage.Skip,WinPanelView.TriggerLobby")]
        public void Scene_PersistentCalls_MatchBaseline(string scenePath, string expectedCsv)
        {
            string actual = string.Join(",", Collect(scenePath, UiPrefabRules.PersistentCalls));

            Assert.AreEqual(expectedCsv, actual, $"actual: {actual}");
        }

        [TestCase(Lobby, "SettingPanelView.hapticToggle")]
        [TestCase(Login, "")]
        [TestCase(Ingame, "IngameScene.sceneAudioDatabase,SettingPanelView.hapticToggle,UIPlaceHolder.restoreVisual")]
        public void Scene_UnboundReferences_MatchBaseline(string scenePath, string expectedCsv)
        {
            string actual = string.Join(",", Collect(scenePath, UiPrefabRules.UnboundReferences));

            Assert.AreEqual(expectedCsv, actual, $"actual: {actual}");
        }

        [TestCase(Lobby, "")]
        [TestCase(Login, "")]
        [TestCase(Ingame, "")]
        public void Scene_BrokenUiReferences_MatchBaseline(string scenePath, string expectedCsv)
        {
            string actual = string.Join(",", Collect(scenePath, UiPrefabRules.BrokenUiReferences));

            Assert.AreEqual(expectedCsv, actual, $"actual: {actual}");
        }

        /// <summary>Runs a rule over every root object of the scene and returns the sorted results.</summary>
        private static string[] Collect(string scenePath, Func<GameObject, string[]> rule)
        {
            var scene = UiPrefabRules.OpenScene(scenePath);
            try
            {
                return scene.GetRootGameObjects().SelectMany(rule).OrderBy(entry => entry, StringComparer.Ordinal).ToArray();
            }
            finally
            {
                UiPrefabRules.CloseScene(scene);
            }
        }
    }
}
