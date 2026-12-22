using System.Linq;
using Component.Celebration;
using NUnit.Framework;
using R3;
using Scene.Ingame.View;
using UnityEngine;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>How the two result panels open after a win show, stepped by hand.</summary>
    [TestFixture]
    public class PanelEntranceTests
    {
        private const string WinPanel = "Assets/Prefabs/UI/Panels/WinPanel.prefab";
        private const string DailyPanel = "Assets/Prefabs/UI/DailyResultsPanel.prefab";
        private const float Frame = 1f / 60f;

        private GameObject screen;

        [SetUp]
        public void SetUp()
        {
            screen = new GameObject("screen", typeof(RectTransform), typeof(Canvas));
            screen.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            ((RectTransform)screen.transform).sizeDelta = new Vector2(1080f, 1920f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(screen);

        private GameObject Open(string path)
        {
            var panel = Object.Instantiate(UiPrefabRules.Load(path), screen.transform, false);
            if (path == WinPanel) panel.GetComponent<WinPanelView>().Show(1240, 96, 312f, "KLO-0000002A", "share text");
            else panel.GetComponent<DailyWinPanelView>().Show(212, 100, 564f, null, 3, "share text");
            LayoutRebuilder.ForceRebuildLayoutImmediate(Card(panel));
            return panel;
        }

        private static void Play(GameObject panel, RectTransform emblem = null)
        {
            if (panel.TryGetComponent<WinPanelView>(out var win)) win.PlayEntrance(emblem);
            else panel.GetComponent<DailyWinPanelView>().PlayEntrance();
        }

        private static void Run(GameObject panel, float seconds)
        {
            panel.TryGetComponent<EmblemLanding>(out var landing);
            for (float passed = 0f; passed < seconds; passed += Frame)
            {
                panel.GetComponent<PanelEntrance>().Advance(Frame);
                if (landing != null) landing.Advance(Frame);
            }
        }

        private static RectTransform Card(GameObject panel) => (RectTransform)panel.transform.Find("Sheet/Safe/Card");

        private static Image Icon(GameObject panel) => panel.transform.Find("Sheet/Safe/Card/Content/Icon").GetComponent<Image>();

        private static void AssertAtRest(GameObject panel)
        {
            var group = Card(panel).GetComponent<CanvasGroup>();
            Assert.AreEqual(1f, group.alpha);
            Assert.IsTrue(group.blocksRaycasts);
            Assert.AreEqual(Vector3.one, Card(panel).localScale);
            Assert.AreEqual(1f, panel.transform.Find("Sheet/Scrim").GetComponent<Image>().canvasRenderer.GetAlpha());
        }

        private RectTransform HeldEmblem()
        {
            var emblem = Object.Instantiate(UiPrefabRules.Load("Assets/Prefabs/Effects/WinEmblem.prefab"), screen.transform, false);
            emblem.transform.localPosition = new Vector3(0f, 60f, 0f);
            return (RectTransform)emblem.transform;
        }

        [TestCase(WinPanel)]
        [TestCase(DailyPanel)]
        public void WhileOpening_ButtonsTakeNoTaps(string path)
        {
            var panel = Open(path);
            var group = Card(panel).GetComponent<CanvasGroup>();

            Play(panel);
            Assert.IsFalse(group.blocksRaycasts);
            Run(panel, 0.33f);
            Assert.IsFalse(group.blocksRaycasts);

            Run(panel, 0.1f);
            AssertAtRest(panel);
        }

        [TestCase(WinPanel)]
        [TestCase(DailyPanel)]
        public void WithoutPlay_NothingMoves(string path)
        {
            var panel = Open(path);

            Run(panel, 0.1f);

            AssertAtRest(panel);
            Assert.IsFalse(panel.GetComponent<PanelEntrance>().IsOpening);
        }

        [TestCase(WinPanel)]
        [TestCase(DailyPanel)]
        public void Hide_InTheMiddle_LeavesThePanelAtRest(string path)
        {
            var panel = Open(path);
            Play(panel, (path == WinPanel) ? HeldEmblem() : null);
            Run(panel, 0.1f);

            if (path == WinPanel) panel.GetComponent<WinPanelView>().Hide();
            else panel.GetComponent<DailyWinPanelView>().Hide();

            AssertAtRest(panel);
            if (path != WinPanel) return;
            Assert.AreEqual(1f, Icon(panel).canvasRenderer.GetAlpha());
            Assert.IsFalse(panel.transform.Find("EmblemFlight").gameObject.activeSelf);
        }

        [Test]
        public void Emblem_FliesFromTheStageToItsPlaceOnTheCard()
        {
            var panel = Open(WinPanel);
            var held = HeldEmblem();
            var flight = (RectTransform)panel.transform.Find("EmblemFlight");

            Play(panel, held);
            Assert.IsTrue(flight.gameObject.activeSelf);
            Assert.Less(Vector3.Distance(held.position, flight.position), 0.5f, "jumps at the hand-over");
            Assert.AreEqual(0f, Icon(panel).canvasRenderer.GetAlpha(), "two emblems at once");

            Run(panel, 0.36f);
            var place = Icon(panel).rectTransform;
            Assert.Less(Vector3.Distance(place.TransformPoint(place.rect.center), flight.position), 2f, "jumps at the landing");
            Assert.AreEqual(1f, flight.localScale.x, 0.01f);

            Run(panel, 0.05f);
            Assert.IsFalse(flight.gameObject.activeSelf);
            Assert.AreEqual(1f, Icon(panel).canvasRenderer.GetAlpha());
        }

        /// <summary>A second Back right after the one that skipped the show must not leave the panel nobody has seen yet.</summary>
        [TestCase(WinPanel)]
        [TestCase(DailyPanel)]
        public void TriggerLobby_WhileOpening_DoesNothing(string path)
        {
            var panel = Open(path);
            int raised = 0;
            var lobby = (path == WinPanel) ? panel.GetComponent<WinPanelView>().OnLobbyObservable : panel.GetComponent<DailyWinPanelView>().OnLobbyObservable;
            using var subscription = lobby.Subscribe(_ => raised++);
            void PressBack()
            {
                if (path == WinPanel) panel.GetComponent<WinPanelView>().TriggerLobby();
                else panel.GetComponent<DailyWinPanelView>().TriggerLobby();
            }

            Play(panel);
            PressBack();
            Assert.AreEqual(0, raised);

            Run(panel, 0.4f);
            PressBack();
            Assert.AreEqual(1, raised);
        }

        /// <summary>The pieces may not cover the buttons, so they are drawn over the scrim and under the card.</summary>
        [TestCase(WinPanel)]
        [TestCase(DailyPanel)]
        public void Burst_IsBetweenScrimAndCard(string path)
        {
            var sheet = UiPrefabRules.Load(path).transform.Find("Sheet");

            CollectionAssert.AreEqual(new[] { "Scrim", "Burst", "Safe" }, sheet.Cast<Transform>().Select(part => part.name));
            Assert.IsFalse(sheet.Find("Burst").GetComponent<Graphic>().raycastTarget);
        }

        [Test]
        public void Burst_HappensOnce()
        {
            var burst = new PanelBurst(3);
            var sparks = new System.Collections.Generic.List<Spark>();

            burst.AddPieces(0f, sparks);
            Assert.AreEqual(70, sparks.Count);
            CollectionAssert.AreEquivalent(new[] { SparkShape.Spade, SparkShape.Heart, SparkShape.Diamond, SparkShape.Club },
                sparks.Select(spark => spark.Shape).Distinct());

            sparks.Clear();
            burst.AddPieces(PanelBurst.Duration, sparks);
            Assert.IsEmpty(sparks);
        }
    }
}
