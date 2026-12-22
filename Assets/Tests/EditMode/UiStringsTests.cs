using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Localization.Tables;

namespace Tests.EditMode
{
    /// <summary>Pins the UI strings the panel restyle adds or edits.</summary>
    [TestFixture]
    public class UiStringsTests
    {
        private const string EnTable = "Assets/Localization/Tables/UI_en.asset";
        private const string KoTable = "Assets/Localization/Tables/UI_ko.asset";
        private const string EmDash = "—";

        /// <summary>Keys kept with no user on purpose: SettingPanelView still has a haptic toggle field, unbound until the row comes back.</summary>
        private static readonly HashSet<string> KeptWithoutUser = new() { "settings.haptic" };

        [TestCase("panel.pause.title", "Paused", "일시정지")]
        [TestCase("settings.section.sound", "Sound", "소리")]
        [TestCase("settings.section.play", "Play", "플레이")]
        [TestCase("settings.section.appearance", "Appearance", "모양")]
        [TestCase("settings.section.about", "About", "정보")]
        [TestCase("lobby.section.games", "Games", "게임")]
        [TestCase("consent.decline", "Decline and quit", "거부하고 종료")]
        [TestCase("brand.studio", "MANGRU", "망루")]
        [TestCase("dialog.shared_deal.body", "You have a {0} game in progress ({1}).\nStart the shared deal instead?",
            "진행 중인 {0} 게임이 있어요 ({1})\n공유받은 판을 새로 시작할까요?")]
        [TestCase("button.continue_saved", "Continue", "이어서 하기")]
        [TestCase("button.start_new", "Start new", "새로 시작")]
        [TestCase("toast.link.update_app", "Update the app to play this deal", "앱을 업데이트하면 이 판을 할 수 있어요")]
        public void NewKeys_ExistInBothLocales(string key, string en, string ko)
        {
            Assert.AreEqual(en, Value(EnTable, key));
            Assert.AreEqual(ko, Value(KoTable, key));
        }

        /// <summary>The Lobby's status lines. A string with {variables} only formats when it is marked smart; otherwise the braces are shown as they are.</summary>
        [TestCase("lobby.daily.status.play", "Play Today's Deal", "오늘의 게임 시작", false)]
        [TestCase("lobby.daily.status.completed", "Completed · Come back tomorrow", "완료 · 내일 다시 도전하세요", false)]
        [TestCase("lobby.continue_time", "Continue · {time}", "계속 · {time}", true)]
        [TestCase("lobby.daily.status.completed_record",
            "Completed · Come back tomorrow\nScore {score} · {time} · {moves:plural:{} move|{} moves}",
            "완료 · 내일 다시 도전하세요\n점수 {score} · {time} · 이동 {moves}회", true)]
        public void LobbyStatusStrings_ExistInBothLocales(string key, string en, string ko, bool smart)
        {
            Assert.AreEqual(en, Value(EnTable, key));
            Assert.AreEqual(ko, Value(KoTable, key));
            Assert.AreEqual(smart, Entry(EnTable, key).IsSmart, "en");
            Assert.AreEqual(smart, Entry(KoTable, key).IsSmart, "ko");
        }

        [TestCase("panel.stats.section.general")]
        [TestCase("panel.stats.section.time")]
        [TestCase("panel.stats.section.moves")]
        [TestCase("panel.stats.section.score")]
        [TestCase("panel.stats.section.streaks")]
        public void StatsSectionHeaders_HaveNoDashes(string key)
        {
            StringAssert.DoesNotContain(EmDash, Value(EnTable, key));
            StringAssert.DoesNotContain(EmDash, Value(KoTable, key));
        }

        /// <summary>
        /// A key nothing refers to is a string nobody sees. Assets refer to keys by id or by name in their YAML
        /// (catalog entries name theirs in displayNameKey), scripts by name;
        /// the string tables themselves do not count.
        /// </summary>
        [Test]
        public void UiKeys_EachHasAUser()
        {
            string assets = string.Join("\n", Directory.EnumerateFiles("Assets", "*.*", SearchOption.AllDirectories)
                .Where(path => path.EndsWith(".prefab") || path.EndsWith(".unity") || path.EndsWith(".asset"))
                .Where(path => !path.Replace('\\', '/').StartsWith("Assets/Localization/Tables/"))
                .Select(File.ReadAllText));
            string scripts = string.Join("\n", Directory.EnumerateFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));

            // An id appears as "m_KeyId: <id>" on a component and as "value: <id>" in a prefab instance's override.
            var numbers = new HashSet<string>(Regex.Matches(assets, @"\b\d{10,}\b").Select(match => match.Value));
            // Names are matched whole: a substring test would count button.play as used by button.play_with_code.
            var names = new HashSet<string>(Regex.Matches(assets, @"^\s*(?:m_Key|displayNameKey): (\S+)\r?$", RegexOptions.Multiline).Select(match => match.Groups[1].Value));

            var shared = AssetDatabase.LoadAssetAtPath<StringTable>(EnTable).SharedData;
            var unused = shared.Entries
                .Where(entry => !KeptWithoutUser.Contains(entry.Key))
                .Where(entry => !numbers.Contains(entry.Id.ToString()) && !names.Contains(entry.Key) && !scripts.Contains($"\"{entry.Key}\""))
                .Select(entry => entry.Key);

            CollectionAssert.IsEmpty(unused);
        }

        /// <summary>Korean wraps at spaces, as Korean is set, not in the middle of a word (TextMeshPro's default breaks between any two syllables).</summary>
        [Test]
        public void KoreanText_WrapsAtSpaces()
        {
            var settings = AssetDatabase.LoadAssetAtPath<TMPro.TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
            Assert.IsNotNull(settings, "TMP Settings not found");
            Assert.IsTrue(new SerializedObject(settings).FindProperty("m_UseModernHangulLineBreakingRules").boolValue);
        }

        private static string Value(string tablePath, string key) => Entry(tablePath, key).Value;

        private static StringTableEntry Entry(string tablePath, string key)
        {
            var table = AssetDatabase.LoadAssetAtPath<StringTable>(tablePath);
            Assert.IsNotNull(table, $"String table not found: {tablePath}");

            var entry = table.GetEntry(key);
            Assert.IsNotNull(entry, $"{key} is missing in {tablePath}");
            return entry;
        }
    }
}
