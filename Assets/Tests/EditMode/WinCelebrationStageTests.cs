using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Component.Card;
using Component.Celebration;
using Cysharp.Threading.Tasks;
using Data.Card;
using Model.Card;
using Model.Game;
using NUnit.Framework;
using R3;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>The stage stepped by hand: how a show ends, what stays up, and what a skip or a cancel leaves.</summary>
    [TestFixture]
    public class WinCelebrationStageTests
    {
        private const string Shell = "Assets/Prefabs/InGame/IngameShell.prefab";
        private const string StagePath = "WinStageCanvas/Stage";
        private const float Frame = 1f / 60f;

        private static readonly IReadOnlyList<IReadOnlyList<UICard>> NoPiles = Array.Empty<IReadOnlyList<UICard>>();

        private GameObject host;
        private WinCelebrationStage stage;
        private CancellationTokenSource cts;
        private List<string> sounds;
        private IDisposable subscription;

        [SetUp]
        public void SetUp()
        {
            host = UnityEngine.Object.Instantiate(UiPrefabRules.Load(Shell).transform.Find("WinStageCanvas").gameObject);
            stage = host.transform.Find("Stage").GetComponent<WinCelebrationStage>();
            stage.ApplySpriteSet(AssetDatabase.LoadAssetAtPath<CardSpriteSet>("Assets/ScriptableObjects/Skins/Cards/Default Card.asset"));
            cts = new CancellationTokenSource();
            sounds = new List<string>();
            subscription = stage.OnSound.Subscribe(sounds.Add);
        }

        [TearDown]
        public void TearDown()
        {
            subscription.Dispose();
            stage.Clear();
            cts.Dispose();
            UnityEngine.Object.DestroyImmediate(host);
        }

        private UniTask Play(IReadOnlyList<IReadOnlyList<UICard>> piles = null) => stage.PlayAsync(WinShowKind.Tower, piles ?? NoPiles, cts.Token);

        private void Run(float seconds)
        {
            for (float passed = 0f; passed < seconds; passed += Frame) stage.Advance(Frame);
        }

        private bool IsUp => stage.gameObject.activeSelf;

        private int VisibleCards => stage.transform.Find("Cards").Cast<Transform>().Count(card => card.gameObject.activeSelf);

        private static bool Completed(UniTask task) => task.Status == UniTaskStatus.Succeeded;

        [Test]
        public void PlaysToTheEnd_AndHoldsTheEmblem()
        {
            var played = Play();
            Run(4.8f);
            Assert.AreEqual(UniTaskStatus.Pending, played.Status, "over too early");

            Run(0.3f);

            Assert.IsTrue(Completed(played));
            Assert.IsTrue(IsUp);
            Assert.AreEqual(0, VisibleCards);
            Assert.IsNotNull(stage.HeldEmblem);
            Assert.AreEqual(9, sounds.Count);
        }

        [Test]
        public void Skip_InTheFirstMoment_IsIgnored()
        {
            var played = Play();
            Run(0.3f);

            stage.Skip();

            Assert.AreEqual(UniTaskStatus.Pending, played.Status);
            Run(1f);
            Assert.AreEqual(UniTaskStatus.Pending, played.Status);
        }

        [Test]
        public void Skip_Later_CompletesWithoutTheRemainingSounds()
        {
            var played = Play();
            Run(0.5f);

            stage.Skip();

            Assert.IsTrue(Completed(played));
            Assert.AreEqual(0, VisibleCards);
            Assert.IsNotNull(stage.HeldEmblem, "the skipped show ends on the same picture");
            Run(5f);
            Assert.IsEmpty(sounds);
        }

        /// <summary>The share text can be late: until the panel opens, only the scrim and the emblem may stay.</summary>
        [Test]
        public void AfterTheEnd_OnlyScrimAndEmblemStay()
        {
            Play().Forget();
            Run(0.5f);
            stage.Skip();

            Run(2f);

            Assert.IsTrue(IsUp);
            Assert.AreEqual(0, VisibleCards);
            Assert.AreEqual(0.3f, stage.transform.Find("Scrim").GetComponent<Image>().color.a, 0.001f);
            Assert.IsNotNull(stage.HeldEmblem);
            Assert.AreEqual(1f, stage.GetComponent<CanvasGroup>().alpha);
        }

        [Test]
        public void Cancel_TakesTheStageDownAtOnce()
        {
            var played = Play();
            Run(2f);

            cts.Cancel();

            Assert.IsFalse(IsUp);
            Assert.AreEqual(UniTaskStatus.Canceled, played.Status);
            Assert.IsNull(stage.HeldEmblem);
        }

        [Test]
        public void Cancel_WhileFading_TakesTheStageDownAtOnce()
        {
            Play().Forget();
            Run(0.5f);
            stage.Skip();
            var lifted = stage.LiftAsync(cts.Token);
            Run(0.1f);

            cts.Cancel();

            Assert.IsFalse(IsUp);
            Assert.AreEqual(UniTaskStatus.Canceled, lifted.Status);
        }

        [Test]
        public void Lift_FadesOutThenSwitchesOff()
        {
            Play().Forget();
            Run(0.5f);
            stage.Skip();

            var lifted = stage.LiftAsync(cts.Token);
            Run(0.2f);
            Assert.IsTrue(IsUp);
            Assert.Less(stage.GetComponent<CanvasGroup>().alpha, 0.5f);

            Run(0.2f);
            Assert.IsFalse(IsUp);
            Assert.IsTrue(Completed(lifted));
        }

        /// <summary>A stage left on without a show would catch every tap of the next game.</summary>
        [Test]
        public void AShowThatCannotStart_LeavesTheStageDown()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => stage.PlayAsync(WinShowKind.None, NoPiles, cts.Token).Forget());

            Assert.IsFalse(IsUp);
            Assert.AreEqual(0, VisibleCards);
        }

        [Test]
        public void AShowThatBreaksMidway_EndsWithItsErrorAndTheStageDown()
        {
            var played = Play();
            Run(1f);
            UnityEngine.Object.DestroyImmediate(stage.transform.Find("Cards").GetChild(0).gameObject);

            stage.Advance(Frame);

            Assert.AreEqual(UniTaskStatus.Faulted, played.Status);
            Assert.IsFalse(IsUp);
            Assert.Throws<MissingReferenceException>(() => played.GetAwaiter().GetResult());
        }

        /// <summary>The app starts even when no skin could be loaded; the table's cards then keep their prefab's faces, and so must the show's.</summary>
        [Test]
        public void WithoutASkin_TheCardsHaveTheDefaultFaces()
        {
            var fresh = UnityEngine.Object.Instantiate(UiPrefabRules.Load(Shell).transform.Find("WinStageCanvas").gameObject);
            try
            {
                var bare = fresh.transform.Find("Stage").GetComponent<WinCelebrationStage>();
                bare.PlayAsync(WinShowKind.Tower, NoPiles, cts.Token).Forget();

                var faces = bare.transform.Find("Cards").GetComponentsInChildren<FlyerCardView>(true)
                    .Select(card => card.transform.Find("Front").GetComponent<Image>().sprite).ToList();
                Assert.AreEqual(FlyerDeck.Count, faces.Distinct().Count(), "every card its own face");
                bare.Clear();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(fresh);
            }
        }

        [Test]
        public void PlaysAgain_AfterACancel()
        {
            Play().Forget();
            Run(2f);
            cts.Cancel();
            cts.Dispose();
            cts = new CancellationTokenSource();

            var played = Play();
            Run(5.1f);

            Assert.IsTrue(Completed(played));
            Assert.AreEqual(1f, stage.GetComponent<CanvasGroup>().alpha);
        }

        /// <summary>
        /// Both scrims change together when the panel opens. The light that gets through them, starting from the show's
        /// darkest scrim, must only ever go down.
        /// </summary>
        [TestCase(0.3f)]
        [TestCase(0.38f)]
        [TestCase(0.5f)]
        public void Lift_NeverBrightensTheTable(float stageScrim)
        {
            const float visible = 0.01f; // less than one 8-bit step on the table's felt
            float darkest = 1f;
            for (float seconds = 0f; seconds <= 0.4f; seconds += 0.005f)
            {
                float through = (1f - (stageScrim * WinCelebrationStage.LiftAlpha(seconds))) * (1f - PanelScrimAt(seconds));
                Assert.Less(through, darkest + visible, $"{seconds} s after the panel opened");
                darkest = Mathf.Min(darkest, through);
            }
        }

        /// <summary>The panel's scrim: #030C0AA8 coming in over 0.3 s.</summary>
        private static float PanelScrimAt(float seconds) => (0xA8 / 255f) * Mathf.Clamp01(seconds / 0.3f);

        [TestCase(4)]
        [TestCase(8)]
        public void RealCards_LeaveAsTheirFlyersDo(int pileCount)
        {
            using var table = new Table(pileCount);

            Play(table.Piles).Forget();
            Run(1.5f);
            int hidden = table.Cards.Count(card => !IsShown(card));
            Assert.AreEqual(VisibleCards * (pileCount / 4), hidden, "each flyer takes its share of real cards");
            Assert.IsTrue(table.Piles.All(pile => IsShown(pile[0])), "piles empty from the top");

            Run(2.5f);
            Assert.IsFalse(table.Cards.Any(IsShown));
        }

        /// <summary>What is hidden follows from the time alone, so anything that shows a card again is undone by the next frame.</summary>
        [Test]
        public void ARealCardShownAgain_GoesBackIntoHiding()
        {
            using var table = new Table(4);
            Play(table.Piles).Forget();
            Run(0.2f);
            var top = table.Piles[0][^1];
            Assert.IsFalse(IsShown(top));

            top.SetVisible(true);
            Run(Frame);

            Assert.IsFalse(IsShown(top));
        }

        [Test]
        public void StageCanvas_SitsBetweenTheTableAndThePanels()
        {
            var shell = UiPrefabRules.Load(Shell).transform;
            var canvas = shell.Find("WinStageCanvas").GetComponent<Canvas>();
            var table = shell.Find("Canvas").GetComponent<Canvas>();
            var panels = shell.Find("PanelCanvas").GetComponent<Canvas>();

            Assert.Greater(canvas.sortingOrder, table.sortingOrder);
            Assert.Less(canvas.sortingOrder, panels.sortingOrder);
            Assert.AreEqual(panels.renderMode, canvas.renderMode);
            Assert.AreEqual(panels.worldCamera, canvas.worldCamera);
            Assert.AreEqual(panels.planeDistance, canvas.planeDistance);
        }

        [Test]
        public void StageParts_AreInDrawingOrderAndOnlyTheCatcherTakesTaps()
        {
            var parts = UiPrefabRules.Load(Shell).transform.Find(StagePath);

            CollectionAssert.AreEqual(new[] { "Scrim", "LightBehind", "Cards", "LightInFront", "Emblem", "TapCatcher" },
                parts.Cast<Transform>().Select(part => part.name));
            CollectionAssert.AreEqual(new[] { "TapCatcher" },
                parts.GetComponentsInChildren<Graphic>(true).Where(graphic => graphic.raycastTarget).Select(graphic => graphic.name));
            Assert.IsFalse(parts.gameObject.activeSelf, "an active stage would catch every tap on the table");
        }

        /// <summary>A spark mesh has one texture, so all its sprites have to come from one atlas.</summary>
        [Test]
        public void SparkSprites_ShareOneTexture()
        {
            foreach (var graphic in UiPrefabRules.Load(Shell).GetComponentsInChildren<SparkGraphic>(true))
            {
                var shapes = new SerializedObject(graphic).FindProperty("shapes");
                Assert.AreEqual(Enum.GetValues(typeof(SparkShape)).Length, shapes.arraySize, graphic.name);
                var textures = Enumerable.Range(0, shapes.arraySize)
                    .Select(i => ((Sprite)shapes.GetArrayElementAtIndex(i).objectReferenceValue).texture).Distinct();
                Assert.AreEqual(1, textures.Count(), graphic.name);
            }
        }

        /// <summary>Unity 6's Graphic does not bring its own CanvasRenderer, and without one it silently draws nothing.</summary>
        [TestCase(Shell)]
        [TestCase("Assets/Prefabs/UI/Panels/WinPanel.prefab")]
        [TestCase("Assets/Prefabs/UI/DailyResultsPanel.prefab")]
        public void SparkGraphics_CanDraw(string path)
        {
            var graphics = UiPrefabRules.Load(path).GetComponentsInChildren<SparkGraphic>(true);

            Assert.IsNotEmpty(graphics);
            foreach (var graphic in graphics) Assert.IsTrue(graphic.TryGetComponent<CanvasRenderer>(out _), graphic.name);
        }

        [Test]
        public void SparkGraphic_DrawsAQuadPerSpark()
        {
            Play().Forget();
            Run(3.7f);
            var light = stage.transform.Find("LightInFront").GetComponent<SparkGraphic>();

            light.Rebuild(CanvasUpdate.PreRender);

            var mesh = light.canvasRenderer.GetMesh();
            Assert.AreEqual(4, mesh.vertexCount, "the tower's one sweep of light");
            // The atlas cuts the glow's empty rim off, so the quad is a little smaller than the spark.
            Assert.AreEqual(880f, mesh.bounds.size.x, 10f);
            Assert.AreEqual(320f, mesh.bounds.size.y, 10f);
        }

        private static bool IsShown(UICard card) => card.GetComponentInChildren<CanvasGroup>(true).alpha > 0f;

        /// <summary>Finished foundations made of real table cards.</summary>
        private sealed class Table : IDisposable
        {
            private readonly GameObject root = new GameObject("table", typeof(RectTransform));

            public IReadOnlyList<IReadOnlyList<UICard>> Piles { get; }
            public IReadOnlyList<UICard> Cards { get; }

            public Table(int pileCount)
            {
                var prefab = UiPrefabRules.Load("Assets/Prefabs/InGame/Card.prefab").GetComponent<UICard>();
                Piles = Enumerable.Range(0, pileCount)
                    .Select(pile => (IReadOnlyList<UICard>)Enumerable.Range(1, 13).Select(rank =>
                    {
                        var card = UnityEngine.Object.Instantiate(prefab, root.transform);
                        card.SetCard(new PlayingCard((Rank)rank, (Suit)((pile % 4) + 1)));
                        return card;
                    }).ToList())
                    .ToList();
                Cards = Piles.SelectMany(pile => pile).ToList();
            }

            public void Dispose() => UnityEngine.Object.DestroyImmediate(root);
        }
    }
}
