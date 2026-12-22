using System.Collections.Generic;
using System.Linq;
using Model.Stats;
using NUnit.Framework;
using Scene.Ingame.View;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>The Daily result panel shows the run it is given: the number, four stat cells and the reveal map.</summary>
    [TestFixture]
    public class DailyResultsPanelTests
    {
        private const string Panel = "Assets/Prefabs/UI/DailyResultsPanel.prefab";
        /// <summary>A sheet's content on the narrowest canvas a sheet has been laid out on (PanelPrefabTests), split four ways.</summary>
        private const float NarrowCellWidth = (966f - (2f * 80f) - (2f * 60f)) / 4f;

        private GameObject panel;
        private DailyWinPanelView view;
        private SerializedObject fields;

        [SetUp]
        public void SetUp()
        {
            panel = Object.Instantiate(UiPrefabRules.Load(Panel));
            view = panel.GetComponent<DailyWinPanelView>();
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

        /// <summary>100 moves; the staircase's first column is turned up on move 10, its last on moves 101 to 1.</summary>
        private static RunTrace Trace() => new RunTrace(new IReadOnlyList<int>[]
        {
            new int[0],
            new[] { 10 },
            new[] { 30, 20 },
            new[] { 40, 30, 5 },
            new[] { 45, 40, 26, 25 },
            new[] { 60, 50, 51, 12, 3 },
            new[] { 101, 76, 75, 70, 33, 1 },
        }, undoCount: 2, stockRecycleCount: 2);

        [Test]
        public void Show_FillsTheNumberAndTheFourCells()
        {
            view.Show(212, 100, 564f, Trace(), 3, "share text");

            Assert.AreEqual("#212", Field<TMP_Text>("numberText").text);
            Assert.AreEqual("9:24", Field<TMP_Text>("timeValueText").text);
            Assert.AreEqual("100", Field<TMP_Text>("moveValueText").text);
            Assert.AreEqual("2", Field<TMP_Text>("undoValueText").text);
            Assert.AreEqual("3", Field<TMP_Text>("deckValueText").text);
            Assert.AreEqual("share text", view.ShareText);
        }

        [Test]
        public void Show_ColoursTheMapAsTheStaircase()
        {
            view.Show(212, 100, 564f, Trace(), 3, "share text");

            var map = new SerializedObject(Field<RevealMapView>("revealMap"));
            var cells = map.FindProperty("cells");
            Assert.AreEqual(36, cells.arraySize);
            System.Func<int, int, Color> at = (row, column) =>
                ((Image)cells.GetArrayElementAtIndex((row * 6) + column).objectReferenceValue).color;
            System.Func<string, Color> colour = name => map.FindProperty(name).colorValue;

            Assert.AreEqual(colour("firstQuarter"), at(0, 0));
            Assert.AreEqual(colour("secondQuarter"), at(0, 1));
            Assert.AreEqual(colour("thirdQuarter"), at(0, 4));
            Assert.AreEqual(colour("lastQuarter"), at(0, 5));
            Assert.AreEqual(colour("blank"), at(1, 0));
            Assert.AreEqual(colour("blank"), at(5, 4));
            Assert.AreEqual(colour("firstQuarter"), at(5, 5));
            var shades = new[] { "blank", "firstQuarter", "secondQuarter", "thirdQuarter", "lastQuarter" }.Select(colour).ToList();
            Assert.AreEqual(shades.Count, shades.Distinct().Count(), "two map colours are the same");
        }

        [Test]
        public void Show_ADayRecordedBeforeTraces_HidesWhatIsUnknown()
        {
            view.Show(212, 100, 564f, null, 3, "share text");

            Assert.IsFalse(Field<GameObject>("undoCell").activeSelf);
            Assert.IsFalse(Field<GameObject>("deckCell").activeSelf);
            Assert.IsFalse(Field<GameObject>("revealMapBox").activeSelf);
            Assert.AreEqual("9:24", Field<TMP_Text>("timeValueText").text);

            view.Show(212, 100, 564f, Trace(), 3, "share text");

            Assert.IsTrue(Field<GameObject>("undoCell").activeSelf);
            Assert.IsTrue(Field<GameObject>("revealMapBox").activeSelf);
        }

        [TestCase("en")]
        [TestCase("ko")]
        public void StatLabels_FitAQuarterOfTheNarrowSheet(string locale)
        {
            var table = AssetDatabase.LoadAssetAtPath<StringTable>($"Assets/Localization/Tables/UI_{locale}.asset");
            var cells = new[] { ("timeValueText", "daily.stat.time"), ("moveValueText", "daily.stat.moves"),
                                ("undoValueText", "daily.stat.undos"), ("deckValueText", "daily.stat.deck") };
            foreach (var (valueField, key) in cells)
            {
                var label = Field<TMP_Text>(valueField).transform.parent.Find("Label").GetComponent<TMP_Text>();
                string text = table.GetEntry(key).Value;
                Assert.LessOrEqual(label.GetPreferredValues(text).x, NarrowCellWidth, $"{key} is too wide: \"{text}\"");
            }
        }

        [Test]
        public void TheSharePreviewText_IsGone()
        {
            Assert.IsFalse(panel.GetComponentsInChildren<Text>(true).Any(), "a legacy Text is left in the panel");
        }
    }
}
