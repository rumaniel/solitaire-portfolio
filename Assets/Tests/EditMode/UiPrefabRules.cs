using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>Shared checks for UI prefabs: wiring that must survive a restyle, and where a part comes from.</summary>
    internal static class UiPrefabRules
    {
        public const string Kit = "Assets/Prefabs/UI/Kit/";

        private static readonly HashSet<string> ProjectAssemblies = new()
        {
            "Scene", "Component", "Core", "Audio", "App", "Assembly-CSharp",
        };

        /// <summary>Loads a prefab asset and fails the test when it does not exist.</summary>
        public static GameObject Load(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab, $"Prefab not found: {prefabPath}");
            return prefab;
        }

        /// <summary>
        /// "Type.Method" of every persistent call under root except LocalizeStringEvent's, sorted.
        /// A call that is switched off, or whose method does not exist with the arguments its mode passes, reads "DEAD Type.Method".
        /// </summary>
        public static string[] PersistentCalls(GameObject root)
        {
            var calls = new List<string>();
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if ((behaviour == null) || (behaviour is LocalizeStringEvent)) continue;

                var property = new SerializedObject(behaviour).GetIterator();
                while (property.Next(true))
                {
                    if (property.name != "m_PersistentCalls") continue;

                    var entries = property.FindPropertyRelative("m_Calls");
                    for (int i = 0; i < entries.arraySize; i++)
                    {
                        var entry = entries.GetArrayElementAtIndex(i);
                        var target = entry.FindPropertyRelative("m_Target").objectReferenceValue;
                        var method = entry.FindPropertyRelative("m_MethodName").stringValue;
                        var mode = (PersistentListenerMode)entry.FindPropertyRelative("m_Mode").intValue;
                        var state = (UnityEventCallState)entry.FindPropertyRelative("m_CallState").intValue;
                        string call = $"{(target != null ? target.GetType().Name : "NULL")}.{method}";
                        calls.Add(CanRun(target, method, mode, state) ? call : $"DEAD {call}");
                    }
                }
            }

            calls.Sort(StringComparer.Ordinal);
            return calls.ToArray();
        }

        private static bool CanRun(UnityEngine.Object target, string method, PersistentListenerMode mode, UnityEventCallState state)
        {
            if ((target == null) || (state == UnityEventCallState.Off)) return false;

            var named = target.GetType().GetMethods().Where(candidate => candidate.Name == method).ToArray();
            switch (mode)
            {
                case PersistentListenerMode.Void:
                    return UnityEventBase.GetValidMethodInfo(target, method, Type.EmptyTypes) != null;
                case PersistentListenerMode.Int:
                    return UnityEventBase.GetValidMethodInfo(target, method, new[] { typeof(int) }) != null;
                case PersistentListenerMode.Float:
                    return UnityEventBase.GetValidMethodInfo(target, method, new[] { typeof(float) }) != null;
                case PersistentListenerMode.String:
                    return UnityEventBase.GetValidMethodInfo(target, method, new[] { typeof(string) }) != null;
                case PersistentListenerMode.Bool:
                    return UnityEventBase.GetValidMethodInfo(target, method, new[] { typeof(bool) }) != null;
                case PersistentListenerMode.Object:
                    return named.Any(candidate => (candidate.GetParameters().Length == 1) && typeof(UnityEngine.Object).IsAssignableFrom(candidate.GetParameters()[0].ParameterType));
                default:
                    // EventDefined: the arguments come from the event's own type, which this helper does not know.
                    return named.Length > 0;
            }
        }

        /// <summary>
        /// "Type.field" of every null object reference on MonoBehaviours from project assemblies under root, sorted.
        /// Skips m_Script, Graphic materials and event listener targets.
        /// </summary>
        public static string[] UnboundReferences(GameObject root)
        {
            var unbound = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null)
                {
                    unbound.Add("MISSING SCRIPT");
                    continue;
                }

                if (!ProjectAssemblies.Contains(behaviour.GetType().Assembly.GetName().Name)) continue;

                var property = new SerializedObject(behaviour).GetIterator();
                bool enterChildren = true;
                while (property.NextVisible(enterChildren))
                {
                    enterChildren = property.propertyType == SerializedPropertyType.Generic;
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (property.objectReferenceValue != null) continue;
                    if ((property.name == "m_Script") || (property.name == "m_Material")) continue;
                    if (property.propertyPath.Contains("m_PersistentCalls")) continue;

                    unbound.Add($"{behaviour.GetType().Name}.{property.propertyPath}");
                }
            }

            return unbound.ToArray();
        }

        public const float MinTextSize = 30f;

        private static readonly HashSet<string> LegacySprites = new()
        {
            "panel base", "border", "button", "button_gold", "button_primary", "button_purble",
            "button_secondary", "button_white", "InputFieldBackground", "Square64_slice", "gear", "trophy", "ci_toweronly",
        };

        private static readonly Color32[] LegacyColors =
        {
            new(0x38, 0x8C, 0x47, 255), new(0x33, 0x99, 0xFF, 255), new(0x66, 0x80, 0xB2, 255), new(0xE8, 0x45, 0x61, 255),
            new(0x3B, 0x3B, 0x59, 255), new(0x40, 0x59, 0x80, 255), new(0x40, 0x40, 0x40, 255), new(0x66, 0xCC, 0x66, 255),
            new(0x4C, 0x4C, 0x4C, 255), new(0xCC, 0x33, 0x33, 255), new(0x1F, 0x1F, 0x1F, 255), new(0x59, 0x59, 0x66, 255),
            new(0x4B, 0x1D, 0x66, 255), UiTokens.StudioPurple,
        };

        /// <summary>Fails when any Image under root still uses the old panel art or one of the old flat colours.</summary>
        /// <param name="allowStudioPurple">True only for the boot screen, the one place the studio purple belongs.</param>
        public static void AssertNoLegacyLook(GameObject root, string label, bool allowStudioPurple = false)
        {
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.sprite != null) Assert.IsFalse(LegacySprites.Contains(image.sprite.name), $"{label}: {image.name} uses {image.sprite.name}");

                Color32 color = image.color;
                if (allowStudioPurple && SameRgb(UiTokens.StudioPurple, color))
                    continue;
                Assert.IsFalse(LegacyColors.Any(legacy => SameRgb(legacy, color)), $"{label}: {image.name} is #{ColorUtility.ToHtmlStringRGB(color)}");
            }
        }

        /// <summary>Fails when any text under root, TextMeshPro or legacy, is smaller than 30.</summary>
        public static void AssertTextIsAtLeast30(GameObject root, string label)
        {
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                Assert.GreaterOrEqual(text.fontSize, MinTextSize, $"{label}: {text.name}");
            foreach (var text in root.GetComponentsInChildren<Text>(true))
                Assert.GreaterOrEqual(text.fontSize, MinTextSize, $"{label}: {text.name}");
        }

        private static bool SameRgb(Color32 a, Color32 b)
        {
            return (a.r == b.r) && (a.g == b.g) && (a.b == b.b);
        }

        /// <summary>Opens a scene as a preview scene: nothing joins the open scene and nothing can be left dirty. Close it with CloseScene.</summary>
        public static UnityEngine.SceneManagement.Scene OpenScene(string scenePath)
        {
            var scene = EditorSceneManager.OpenPreviewScene(scenePath);
            Assert.IsTrue(scene.IsValid(), $"Scene not found: {scenePath}");
            return scene;
        }

        public static void CloseScene(UnityEngine.SceneManagement.Scene scene)
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        /// <summary>
        /// "Type.field on ObjectName" for every reference a Unity UI component needs and does not have, sorted:
        /// scroll content and viewport, a tinted control's target graphic, a toggle's check, a slider's fill,
        /// a dropdown's template and texts, an input field's text and viewport, a Mask with nothing to mask by.
        /// </summary>
        public static string[] BrokenUiReferences(GameObject root)
        {
            var broken = new List<string>();
            void Require(UnityEngine.Object reference, UnityEngine.Component owner, string field)
            {
                if (reference == null) broken.Add($"{owner.GetType().Name}.{field} on {owner.name}");
            }

            foreach (var scroll in root.GetComponentsInChildren<ScrollRect>(true))
            {
                Require(scroll.content, scroll, "content");
                Require(scroll.viewport, scroll, "viewport");
            }

            foreach (var control in root.GetComponentsInChildren<Selectable>(true))
            {
                if (control.transition != Selectable.Transition.None) Require(control.targetGraphic, control, "targetGraphic");
            }

            foreach (var toggle in root.GetComponentsInChildren<Toggle>(true)) Require(toggle.graphic, toggle, "graphic");
            foreach (var slider in root.GetComponentsInChildren<Slider>(true)) Require(slider.fillRect, slider, "fillRect");

            foreach (var dropdown in root.GetComponentsInChildren<TMP_Dropdown>(true))
            {
                Require(dropdown.template, dropdown, "template");
                Require(dropdown.captionText, dropdown, "captionText");
                Require(dropdown.itemText, dropdown, "itemText");
            }

            foreach (var field in root.GetComponentsInChildren<TMP_InputField>(true))
            {
                Require(field.textComponent, field, "textComponent");
                Require(field.textViewport, field, "textViewport");
            }

            foreach (var mask in root.GetComponentsInChildren<Mask>(true)) Require(mask.GetComponent<Graphic>(), mask, "graphic");

            broken.Sort(StringComparer.Ordinal);
            return broken.ToArray();
        }

        /// <summary>Objects that carry a CanvasRenderer with nothing to draw: leftovers of a removed image or text, each still a canvas batch entry.</summary>
        public static string[] BareCanvasRenderers(GameObject root)
        {
            return root.GetComponentsInChildren<CanvasRenderer>(true)
                .Where(renderer => renderer.GetComponent<Graphic>() == null)
                .Select(renderer => renderer.name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
        }

        /// <summary>True when go, or the prefab chain it comes from, is an object of the prefab at prefabPath.</summary>
        public static bool ComesFrom(GameObject go, string prefabPath)
        {
            UnityEngine.Object current = go;
            while (current != null)
            {
                if (AssetDatabase.GetAssetPath(current) == prefabPath) return true;
                current = PrefabUtility.GetCorrespondingObjectFromSource(current);
            }

            return false;
        }
    }
}
