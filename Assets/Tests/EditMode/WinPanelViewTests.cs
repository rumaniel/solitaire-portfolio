using NUnit.Framework;
using Scene.Ingame.View;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>The win panel offers the challenge only when there is one to share.</summary>
    [TestFixture]
    public class WinPanelViewTests
    {
        private const string Panel = "Assets/Prefabs/UI/Panels/WinPanel.prefab";

        private GameObject panel;
        private WinPanelView view;
        private SerializedObject fields;

        [SetUp]
        public void SetUp()
        {
            panel = Object.Instantiate(UiPrefabRules.Load(Panel));
            view = panel.GetComponent<WinPanelView>();
            fields = new SerializedObject(view);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(panel);

        private T Field<T>(string name) where T : Object
        {
            var value = fields.FindProperty(name).objectReferenceValue as T;
            Assert.IsNotNull(value, $"{name} is not set on the prefab");
            return value;
        }

        [Test]
        public void Show_WithShareText_ShowsTheCodeAndBothButtons()
        {
            view.Show(1240, 96, 312f, "KLO-0000002A", "share text");

            Assert.AreEqual("KLO-0000002A", Field<TMP_Text>("gameCodeText").text);
            Assert.AreEqual("share text", view.ShareText);
            Assert.IsTrue(Field<GameObject>("codeRow").activeSelf);
            Assert.IsTrue(Field<GameObject>("shareButtons").activeSelf);
        }

        [Test]
        public void Show_WithoutShareText_HidesTheCodeAndBothButtons()
        {
            view.Show(1240, 96, 312f, "KLO-0000002A", "share text");
            view.Show(1240, 96, 312f, string.Empty, string.Empty);

            Assert.AreEqual(string.Empty, view.ShareText);
            Assert.IsFalse(Field<GameObject>("codeRow").activeSelf);
            Assert.IsFalse(Field<GameObject>("shareButtons").activeSelf);
        }

        /// <summary>Hiding the rows must take the code text and both share buttons with them.</summary>
        [Test]
        public void Rows_HoldTheCodeTextAndTheShareButtons()
        {
            var codeRow = Field<GameObject>("codeRow").transform;
            var shareButtons = Field<GameObject>("shareButtons").transform;

            Assert.IsTrue(Field<TMP_Text>("gameCodeText").transform.IsChildOf(codeRow));
            Assert.IsTrue(Field<Button>("copyButton").transform.IsChildOf(shareButtons));
            Assert.IsTrue(Field<Button>("twitterButton").transform.IsChildOf(shareButtons));
        }
    }
}
