using System.Linq;
using System.Reflection;
using Data.Audio;
using NUnit.Framework;
using UnityEditor;

namespace Tests.EditMode
{
    /// <summary>A key with no entry or no clip plays nothing and says nothing, so the win sounds are checked here.</summary>
    [TestFixture]
    public class WinSoundTests
    {
        private static string[] Keys => typeof(AudioCatalog.Win).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => (string)field.GetRawConstantValue()).ToArray();

        [TestCaseSource(nameof(Keys))]
        public void EveryWinSound_HasAClipQuieterThanTheJingle(string key)
        {
            var database = AssetDatabase.LoadAssetAtPath<AudioDatabaseAsset>("Assets/ScriptableObjects/Audio/AudioDatabase.asset");
            var entry = database.Get(key);

            Assert.IsNotNull(entry, $"{key} has no entry");
            Assert.IsTrue(entry.ClipReference.HasClip, $"{key} has no clip");
            Assert.Less(entry.Volume, database.Get(AudioCatalog.Game.Win).Volume);
        }
    }
}
