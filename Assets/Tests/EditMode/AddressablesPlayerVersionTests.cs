using System.Collections.Generic;
using Editor.Tools;
using NUnit.Framework;
using UnityEditor.AddressableAssets;

namespace Tests.EditMode
{
    [TestFixture]
    public class AddressablesPlayerVersionTests
    {
        private const string BundleVersion = "0.0.19";

        private static string Resolve(Dictionary<string, string> env) =>
            AddressablesPlayerVersion.Resolve(BundleVersion, key => env.TryGetValue(key, out var value) ? value : null);

        private static Dictionary<string, string> GitHubEnv(string eventName, string refType, string refName) => new()
        {
            ["GITHUB_EVENT_NAME"] = eventName,
            ["GITHUB_REF_TYPE"] = refType,
            ["GITHUB_REF_NAME"] = refName,
            ["GITHUB_RUN_ID"] = "48236049208",
        };

        [Test]
        public void ReleaseTagPush_KeepsBundleVersion()
        {
            Assert.AreEqual("0.0.19", Resolve(GitHubEnv("push", "tag", "v0.0.19")));
        }

        [Test]
        public void TagPushForAnotherVersion_GetsCiSuffix()
        {
            Assert.AreEqual("0.0.19-ci.48236049208", Resolve(GitHubEnv("push", "tag", "v0.0.18")));
        }

        [Test]
        public void DispatchOnReleaseTag_GetsCiSuffix()
        {
            Assert.AreEqual("0.0.19-ci.48236049208", Resolve(GitHubEnv("workflow_dispatch", "tag", "v0.0.19")));
        }

        [TestCase("workflow_dispatch", "feat/game-code-share")]
        [TestCase("pull_request", "161/merge")]
        [TestCase("push", "main")]
        public void BranchRun_GetsCiSuffix(string eventName, string refName)
        {
            Assert.AreEqual("0.0.19-ci.48236049208", Resolve(GitHubEnv(eventName, "branch", refName)));
        }

        [Test]
        public void OutsideCi_GetsDevSuffix()
        {
            Assert.AreEqual("0.0.19-dev", Resolve(new Dictionary<string, string>()));
        }

        [Test]
        public void AddressablesSettings_ResolvePlayerVersionThroughThisRule()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;

            Assert.AreEqual(AddressablesPlayerVersion.Current, settings.PlayerBuildVersion);
        }
    }
}
