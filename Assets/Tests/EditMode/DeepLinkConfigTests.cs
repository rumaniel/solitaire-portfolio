using System.IO;
using System.Xml;
using Data.App;
using Model.Game;
using NUnit.Framework;
using Service.DeepLinkService;
using Service.ShareService;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The shared link lives in AppConfig, the Android filter and the parser. These tests fail when one of
    /// the three moves without the others.
    /// </summary>
    [TestFixture]
    public class DeepLinkConfigTests
    {
        private const string AppConfigPath = "Assets/ScriptableObjects/App/AppConfig.asset";
        private const string ManifestRelativePath = "Plugins/Android/DeepLinkManifest.androidlib/AndroidManifest.xml";
        private const string AndroidNs = "http://schemas.android.com/apk/res/android";
        private const string Code = "KL3-1A2B3C4D";

        [Test]
        public void SharedLink_FromAppConfig_ParsesToItsDeal()
        {
            var config = AssetDatabase.LoadAssetAtPath<AppConfig>(AppConfigPath);
            Assert.IsNotNull(config, $"AppConfig not found at {AppConfigPath}");

            var link = DeepLinkParser.Parse(ChallengeShareTextBuilder.Link(config.ChallengePlayUrl, Code));

            Assert.AreEqual(PendingLinkKind.Deal, link?.Kind);
            Assert.AreEqual(Code, link.Code);
        }

        [Test]
        public void ManifestFilter_ClaimsTheLinkTheParserReads()
        {
            var path = Path.Combine(Application.dataPath, ManifestRelativePath);
            var doc = new XmlDocument();
            doc.Load(path);
            var data = (XmlElement)doc.SelectSingleNode("//intent-filter/data");
            Assert.IsNotNull(data, $"No intent-filter data in {path}");

            var url = data.GetAttribute("scheme", AndroidNs) + "://" + data.GetAttribute("host", AndroidNs)
                + data.GetAttribute("pathPrefix", AndroidNs) + "?c=" + Code;

            Assert.AreEqual(PendingLinkKind.Deal, DeepLinkParser.Parse(url)?.Kind, url);
        }
    }
}
