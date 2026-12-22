using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>Pins the boot screen (App scene): the studio lockup on the studio purple, the same image the splash shows.</summary>
    [TestFixture]
    public class AppSceneTests
    {
        private const string App = "Assets/Scenes/App.unity";

        private UnityEngine.SceneManagement.Scene scene;
        private Transform canvas;

        [SetUp]
        public void OpenApp()
        {
            scene = UiPrefabRules.OpenScene(App);
            canvas = scene.GetRootGameObjects().Single(root => root.name == "Canvas").transform;
        }

        [TearDown]
        public void CloseApp()
        {
            UiPrefabRules.CloseScene(scene);
        }

        [Test]
        public void Boot_IsTheStudioLockupOnPurple()
        {
            Assert.AreEqual(0f, canvas.GetComponent<CanvasScaler>().matchWidthOrHeight, "the lockup must have the splash's width-relative size");
            Assert.AreEqual(UiTokens.StudioPurple, (Color32)canvas.Find("Background").GetComponent<Image>().color);

            var logo = canvas.GetComponentsInChildren<Image>(true).Single(image => image.sprite != null && image.sprite.name == "studio_lockup");
            var rect = (RectTransform)logo.transform;
            Assert.AreEqual(new Vector2(1080f, 1080f), rect.sizeDelta);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), rect.anchorMin);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), rect.anchorMax);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), rect.pivot);
            Assert.AreEqual(Vector2.zero, rect.anchoredPosition);
            Assert.IsTrue(logo.preserveAspect);

            var parent = (RectTransform)rect.parent;
            if (parent != canvas)
            {
                Assert.AreEqual(Vector2.zero, parent.anchorMin, $"{parent.name} is not full-screen");
                Assert.AreEqual(Vector2.one, parent.anchorMax, $"{parent.name} is not full-screen");
                Assert.AreEqual(Vector2.zero, parent.offsetMin, $"{parent.name} is not full-screen");
                Assert.AreEqual(Vector2.zero, parent.offsetMax, $"{parent.name} is not full-screen");
            }

            // Localization is not loaded yet at boot: the studio name is baked into the lockup, never a text object.
            CollectionAssert.IsEmpty(canvas.GetComponentsInChildren<TMP_Text>(true).Select(text => text.name), "text on the boot screen");
            UiPrefabRules.AssertNoLegacyLook(canvas.gameObject, App, allowStudioPurple: true);
        }
    }
}
