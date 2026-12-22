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
    /// <summary>Pins the Login screen: the loading screen every launch passes through, and the consent sheet over it on the first run.</summary>
    [TestFixture]
    public class LoginSceneTests
    {
        private const string Login = "Assets/Scenes/Login.unity";
        private const int ConsentOrder = 200;

        private UnityEngine.SceneManagement.Scene scene;
        private GameObject[] roots;
        private Transform canvas;

        [SetUp]
        public void OpenLogin()
        {
            scene = UiPrefabRules.OpenScene(Login);
            roots = scene.GetRootGameObjects();
            canvas = roots.Single(root => root.name == "Canvas").transform;
        }

        [TearDown]
        public void CloseLogin()
        {
            UiPrefabRules.CloseScene(scene);
        }

        [Test]
        public void Canvas_MatchesWidth()
        {
            Assert.AreEqual(0f, canvas.GetComponent<CanvasScaler>().matchWidthOrHeight, "the mark must have one size on every phone");
        }

        /// <summary>The selected table felt, like the Lobby; before the theme paints it, the first frame is the default flat felt.</summary>
        [Test]
        public void Background_ShowsTheTableTheme()
        {
            var background = canvas.Find("Background");
            var image = background.GetComponent<Image>();
            Assert.AreEqual("Square64", image.sprite.name);
            Assert.AreEqual(BrandSettingsTests.Felt, (Color32)image.color);
            var view = background.GetComponents<MonoBehaviour>().SingleOrDefault(part => part.GetType().Name == "TableBackgroundView");
            Assert.IsNotNull(view, "no TableBackgroundView");
            Assert.AreEqual(image, new SerializedObject(view).FindProperty("target").objectReferenceValue);
        }

        [Test]
        public void Mark_IsCentred()
        {
            var mark = canvas.GetComponentsInChildren<Image>(true).Single(image => image.sprite != null && image.sprite.name == "brand_mark");
            var rect = (RectTransform)mark.transform;
            Assert.AreEqual(canvas, rect.parent, "centred on the canvas itself");
            Assert.AreEqual(new Vector2(300f, 420f), rect.sizeDelta);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), rect.anchorMin);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), rect.anchorMax);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), rect.pivot);
            Assert.AreEqual(Vector2.zero, rect.anchoredPosition);
            Assert.IsTrue(mark.preserveAspect);
            Assert.IsFalse(mark.raycastTarget, "the full-screen tap button lies under it");
        }

        [Test]
        public void Wordmark_IsKeyed()
        {
            var texts = canvas.GetComponentsInChildren<TMP_Text>(true);
            var name = texts.Single(text => KeyOf(text) == "brand.name");
            var studio = texts.Single(text => KeyOf(text) == "brand.studio");

            Assert.AreEqual(96f, name.fontSize);
            Assert.AreEqual(FontStyles.Bold, name.fontStyle);
            Assert.AreEqual(new Color32(255, 255, 255, 255), (Color32)name.color);
            Assert.AreEqual(40f, studio.fontSize);
            Assert.AreEqual(FontStyles.Bold, studio.fontStyle);
            Assert.AreEqual(UiTokens.Accent, (Color32)studio.color);
            Assert.AreEqual(50f, studio.characterSpacing);

            var studioRect = (RectTransform)studio.transform;
            Assert.AreEqual(new Vector2(0.5f, 0.5f), studioRect.anchorMin);
            Assert.AreEqual(1f, studioRect.pivot.y, "positioned by its top");
            Assert.AreEqual(-258f, studioRect.anchoredPosition.y, "the wordmark starts 258 under the canvas centre");

            var nameRect = (RectTransform)name.transform;
            Assert.AreEqual(new Vector2(0.5f, 0.5f), nameRect.anchorMin);
            Assert.AreEqual(1f, nameRect.pivot.y, "positioned by its top");
            Assert.AreEqual(-324f, nameRect.anchoredPosition.y, "the name's line starts 6 under the studio line's 60");
            Assert.Less(nameRect.anchoredPosition.y, studioRect.anchoredPosition.y - studio.fontSize, "the name sits under the studio line");
        }

        [Test]
        public void Dots_AreAnimated()
        {
            var animator = canvas.GetComponentsInChildren<Animator>(true).Single();
            Assert.AreEqual("LoadingDots", animator.runtimeAnimatorController.name);
            var dots = animator.GetComponentsInChildren<Image>(true);
            Assert.AreEqual(3, dots.Length);
            foreach (var dot in dots)
            {
                Assert.AreEqual(new Vector2(27f, 27f), ((RectTransform)dot.transform).rect.size == Vector2.zero ? ((RectTransform)dot.transform).sizeDelta : ((RectTransform)dot.transform).rect.size, dot.name);
                Assert.AreEqual(new Color32(242, 184, 36, 255), (Color32)new Color(dot.color.r, dot.color.g, dot.color.b, 1f), dot.name);
                Assert.IsFalse(dot.raycastTarget, dot.name);
            }

            var group = (RectTransform)animator.transform;
            Assert.AreEqual(new Vector2(0.5f, 0f), group.anchorMin, "hangs from the bottom");
            Assert.AreEqual(174f, group.anchoredPosition.y);
            Assert.IsNotNull(group.parent.GetComponents<MonoBehaviour>().SingleOrDefault(part => part.GetType().Name == "SafeAreaFitter"), "not inside the safe area");
        }

        [Test]
        public void Login_HasNoDebugText()
        {
            foreach (var name in new[] { "Text UserId", "Text UUID", "Status Anchor", "Login Anchor", "Icon Background" })
                Assert.IsNull(canvas.GetComponentsInChildren<Transform>(true).FirstOrDefault(part => part.name == name), name);
            Assert.IsFalse(roots.Any(root => root.name == "LanguageDropdown"), "the language choice lives in the consent sheet and Settings");
            foreach (var text in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.GetComponentInParent<MonoBehaviour>(true) is var owner && owner != null && owner.GetType().Name == "QuitConfirmView") continue;
                Assert.IsNotNull(KeyOf(text), $"{text.name} has no string key");
            }
        }

        [Test]
        public void StartButton_CallsOnClickStart()
        {
            var button = canvas.Find("Button").GetComponent<Button>();
            Assert.AreEqual(1, button.onClick.GetPersistentEventCount());
            Assert.AreEqual("OnClickStart", button.onClick.GetPersistentMethodName(0));
            UiPrefabRules.AssertNoLegacyLook(canvas.gameObject, Login);
            UiPrefabRules.AssertTextIsAtLeast30(canvas.gameObject, Login);
        }

        private static string KeyOf(TMP_Text text)
        {
            var localized = text.GetComponent<LocalizeStringEvent>();
            if (localized == null || localized.StringReference.IsEmpty) return null;
            var shared = AssetDatabase.LoadAssetAtPath<StringTable>("Assets/Localization/Tables/UI_en.asset").SharedData;
            return shared.GetEntry(localized.StringReference.TableEntryReference.KeyId)?.Key;
        }

        /// <summary>Back while the consent sheet is open opens the quit confirmation; it has to draw above the sheet.</summary>
        [Test]
        public void QuitConfirm_DrawsAboveTheConsentSheet()
        {
            var consent = roots.Single(root => root.name == "ConsentDialog").GetComponent<Canvas>();
            Assert.AreEqual(ConsentOrder, consent.sortingOrder);

            var quit = roots.SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).Single(part => part.GetType().Name == "QuitConfirmView");
            var canvas = quit.GetComponent<Canvas>();
            Assert.IsNotNull(canvas, "the quit confirmation draws inside the Login canvas, under the consent sheet");
            Assert.IsTrue(canvas.overrideSorting);
            Assert.Greater(canvas.sortingOrder, ConsentOrder);
            Assert.IsNotNull(quit.GetComponent<UnityEngine.UI.GraphicRaycaster>(), "a nested canvas needs its own raycaster to take taps");
        }
    }
}
