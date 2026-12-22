using NUnit.Framework;
using Component.EventSystem;
using Scene.Lobby;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>Checks the guard helper itself, so a blind spot in it cannot hide a broken prefab.</summary>
    [TestFixture]
    public class UiPrefabRulesTests
    {
        [Test]
        public void UnboundReferences_ReportsNullArrayElements()
        {
            var host = new GameObject("host");
            try
            {
                var serialized = new SerializedObject(host.AddComponent<LobbyComponent>());
                serialized.FindProperty("tiles").arraySize = 1;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                CollectionAssert.Contains(UiPrefabRules.UnboundReferences(host), "LobbyComponent.tiles.Array.data[0]");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        /// <summary>A call that cannot run must not read like a live one: the first wiring baseline recorded a dead Back action as working.</summary>
        [Test]
        public void PersistentCalls_MarksCallsThatCannotRun()
        {
            var host = new GameObject("host", typeof(RectTransform));
            try
            {
                var button = host.AddComponent<Button>();
                var layer = host.AddComponent<BackButtonLayer>();
                var serialized = new SerializedObject(layer);
                var calls = serialized.FindProperty("onBack.m_PersistentCalls.m_Calls");
                calls.arraySize = 2;
                SetVoidCall(calls.GetArrayElementAtIndex(0), button, "OnSubmit");
                SetVoidCall(calls.GetArrayElementAtIndex(1), button, "Select");
                serialized.ApplyModifiedPropertiesWithoutUndo();

                CollectionAssert.AreEqual(new[] { "Button.Select", "DEAD Button.OnSubmit" }, UiPrefabRules.PersistentCalls(host));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        /// <summary>The studio purple is close to the banned old purple (#4B1D66) and is banned too, except on the boot screen.</summary>
        [Test]
        public void LegacyLook_RejectsTheStudioPurpleOutsideTheBootScreen()
        {
            var host = new GameObject("host", typeof(RectTransform));
            try
            {
                host.AddComponent<Image>().color = UiTokens.StudioPurple;

                Assert.Throws<AssertionException>(() => UiPrefabRules.AssertNoLegacyLook(host, "game UI"));
                Assert.DoesNotThrow(() => UiPrefabRules.AssertNoLegacyLook(host, "boot screen", allowStudioPurple: true));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void BrokenUiReferences_ReportsEachKind()
        {
            var host = new GameObject("host", typeof(RectTransform));
            // Inactive from the start: the bare controls below are missing parts their own OnEnable expects.
            host.SetActive(false);
            try
            {
                Add<ScrollRect>(host, "scroll").viewport = (RectTransform)host.transform.Find("scroll");
                var bareScroll = Add<ScrollRect>(host, "bare scroll");
                bareScroll.content = (RectTransform)bareScroll.transform;
                Add<Button>(host, "button");
                Add<Toggle>(host, "toggle").transition = Selectable.Transition.None;
                Add<Slider>(host, "slider").transition = Selectable.Transition.None;
                Add<TMP_Dropdown>(host, "dropdown").transition = Selectable.Transition.None;
                Add<TMP_InputField>(host, "field").transition = Selectable.Transition.None;
                Add<Mask>(host, "mask");

                CollectionAssert.AreEqual(
                    new[]
                    {
                        "Button.targetGraphic on button",
                        "Mask.graphic on mask",
                        "ScrollRect.content on scroll",
                        "ScrollRect.viewport on bare scroll",
                        "Slider.fillRect on slider",
                        "TMP_Dropdown.captionText on dropdown",
                        "TMP_Dropdown.itemText on dropdown",
                        "TMP_Dropdown.template on dropdown",
                        "TMP_InputField.textComponent on field",
                        "TMP_InputField.textViewport on field",
                        "Toggle.graphic on toggle",
                    },
                    UiPrefabRules.BrokenUiReferences(host));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        private static T Add<T>(GameObject host, string name) where T : UnityEngine.Component
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(host.transform, false);
            return child.AddComponent<T>();
        }

        private static void SetVoidCall(SerializedProperty call, Object target, string method)
        {
            call.FindPropertyRelative("m_Target").objectReferenceValue = target;
            call.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue = target.GetType().AssemblyQualifiedName;
            call.FindPropertyRelative("m_MethodName").stringValue = method;
            call.FindPropertyRelative("m_Mode").intValue = 1;
            call.FindPropertyRelative("m_CallState").intValue = 2;
        }
    }
}
