# Win Celebration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every win in every game plays one of three card shows (tower, carousel, fireworks), shuffled, skippable with a tap, and hands over to the result panel without covering its buttons.

**Architecture:** One stage on its own canvas (sorting order 5) in `IngameShell.prefab` owns 52 light card images. Each show is a seeded pure class, "time → card poses, sparks, emblem", so EditMode tests pin it. `IngameShellView.CelebrateWinAsync` is the single entry both presenters call: it plays the show, waits for the panel's content, opens the panel, and always takes the stage down. The panel side owns the opening motion, the 70-piece burst and the emblem's landing, because the stage draws behind the panel canvas.

**Tech Stack:** Unity 6000.3 (built-in pipeline, uGUI), C#, VContainer, R3, UniTask, NaughtyAttributes, NUnit EditMode.

**Spec:** `Docs/superpowers/specs/2026-12-17-win-celebration-design.md` (Korean, approved 2026-12-17). Motion reference: the script in `.superpowers/brainstorm/win-celebration/mockup.html` (`Tower`, `Wheel`, `Fire`, `panel`).

**As built:** finished on 2026-12-17; where the code differs from the steps below, the code is right. The stage canvas stays on and its child `Stage` is switched; the stage fades with a smoothstep, not `(1 − u)²`; `HideEmblem` became `HandOverEmblem` and `IsUp` was not needed; the panel burst and the removal of the panel's confetti came with Task 5, the show order with Task 6. A show that fails takes its stage down and the panel still opens. The reasons are in the spec's last section.

## Global Constraints

- Coordinates: screen centre is the origin, +y up, units are pixels of the 1080×1920 reference. Card size is `Card.prefab`'s 147×199.5 times the show's scale, never the sprite's own size.
- Panel opens at 4.95 s (tower), 4.75 s (carousel), 5.0 s (fireworks) after the stage comes up. Stage fade 0.35 s; panel scrim 0.3 s, fade 0.22 s, scale and button block 0.38 s.
- A tap or Back completes the show (same panel, same share text); taps in the first 0.4 s do nothing. A cancel (new game, restart, game switch, leaving) takes the stage down at once with no panel.
- The win is stored at the win instant, as today. Panel values are read at the win instant.
- No new audio files, no particle systems, no saved state for the order of shows.
- The Lobby's Daily results open exactly as now.
- Layering: Model ← Data ← Service ← Component ← Scene. Services take constructor parameters; presenters `[Inject]`. Comments: XML summaries, inline only for *why*. 4 spaces, parenthesised binary operators.
- Private names the capture snippets reflect on stay: `panel`, `numberText`, `copyButton`, `autoCompleteInProgress`, `ExecuteHintMove`.
- Branch `feat/win-celebration`. Never stage `Assets/Fonts/NotoSansKR-Regular SDF.asset`, `ProjectSettings/GvhProjectSettings.xml`, `.vscode/`. Commits wait for the owner's word; each task ends with a dev-loop checkpoint (compile, EditMode tests) instead.

## Review Focus

1. **The winning move's card is still flying when the show starts.** Its landing calls `SetVisible(true)` on the real card, which would leave a card on an emptied pile. → the show waits for moves to land and re-applies the hidden range every frame (Task 4 test `Advance_HidesLaunchedCardsAgain`).
2. **Pause was opened (Back) while auto-complete was finishing.** The show must not play, nor the win panel open, under the pause panel. → the show waits until Pause closes; New Game/Restart from Pause cancels it (Task 6).
3. **The share text or the Daily record is late, or the record is null.** Late: the stage holds its scrim and emblem. Null: the stage comes down, no panel (Task 6; Task 4 test `AfterTheEnd_OnlyScrimAndEmblemStay`).
4. **Back pressed twice quickly.** The first skips; the second must not leave for the Lobby while the panel is still opening (Task 5 test `TriggerLobby_WhileOpening_DoesNothing`).
5. **A skin whose sprites have another size or aspect (Plain, 100×144), and Spider's 104 cards.** Cards keep the 147×199.5 frame; every real card is hidden exactly once (Task 2 tests).

---

## File Structure

| File | Responsibility |
|---|---|
| `Model/Game/WinShowKind.cs` | `None, Tower, Carousel, Fireworks` |
| `Service/WinShowService/{IWinShowService,WinShowService}.cs` | which show is next |
| `Component/Celebration/{CardPose,EmblemPose,Spark,SparkShape,ShowSound,FlyerStart}.cs` | immutable values of one frame |
| `Component/Celebration/{IWinShow,TowerShow,CarouselShow,FireworksShow,WinShowFactory,ShowEasing}.cs` | the shows, pure |
| `Component/Celebration/FlyerDeck.cs` | which real cards each of the 52 flyers stands for, pure |
| `Component/Celebration/PanelBurst.cs` | the 70 pieces at time t, pure |
| `Component/Celebration/{SparkGraphic,FlyerCardView,EmblemView}.cs` | drawing |
| `Component/Celebration/WinCelebrationStage.cs` | clock, skip, hold, fade, sounds |
| `Component/Celebration/{PanelEntrance,EmblemLanding}.cs` | panel side |
| `Prefabs/Effects/{WinFlyerCard,WinEmblem}.prefab`, `WinLight.mat` | parts; additive material |
| `Sprites/Particle/{win_dot,win_glow}.png` | join the existing Particle atlas with the four suits |

---

### Task 1: The next show

**Files:** Create `Assets/Scripts/Model/Game/WinShowKind.cs`, `Assets/Scripts/Service/WinShowService/IWinShowService.cs`, `WinShowService.cs`; modify `Assets/Scripts/App/AppLifetimeScope.cs`; test `Assets/Tests/EditMode/WinShowServiceTests.cs`.

**Interfaces:** Produces `enum WinShowKind { None = 0, Tower = 1, Carousel = 2, Fireworks = 3 }`, `IWinShowService { WinShowKind Next(); }`, `WinShowService(System.Random random)`.

- [ ] Tests: `Next_ThreeInARow_AreAllThree` (for seeds 0..49, each consecutive group of three is the full set); `Next_NeverRepeats` (300 draws per seed, no two neighbours equal, never `None`).
- [ ] Implement: Fisher–Yates over a three-slot bag; when a fresh bag starts with the last one shown, swap its first with its last.
- [ ] Register in `AppLifetimeScope` as a singleton: `builder.Register<IWinShowService>(_ => new WinShowService(new System.Random()), Lifetime.Singleton)`.
- [ ] Checkpoint: compile, tests green.

### Task 2: Where the 52 flyers come from

**Files:** Create `FlyerDeck.cs`, `FlyerStart.cs`; test `Assets/Tests/EditMode/FlyerDeckTests.cs`. Modify `UICardsController` (replace `GetFoundationCards` with `GetFoundationPiles`).

**Interfaces:** Produces
- `FlyerStart(PlayingCard card, Vector2 position, float scale)`
- `FlyerDeck.Count = 52`
- `static List<T> FlyerDeck.TopsFirst<T>(IReadOnlyList<IReadOnlyList<T>> piles)` — piles are bottom→top; one from each pile in turn, tops first, empty piles skipped
- `static int FlyerDeck.FirstEntry(int flyer, int entryCount)` = `⌊flyer·entryCount/52⌋`; the flyer's share ends where the next one's starts
- `static IReadOnlyList<PlayingCard> FlyerDeck.StandardDeck()` — King→Ace, four suits per rank
- `static IReadOnlyList<FlyerStart> FlyerDeck.FromBelow(float stageHeight)` — x = `((i % 7) − 3)·14`, y = `−stageHeight/2 − 140`, scale 1
- `UICardsController.GetFoundationPiles() : IReadOnlyList<IReadOnlyList<UICard>>`

- [ ] Tests: `Shares_CoverEveryEntryOnce` for 52 and 104; `TopsFirst_TakesKingsThenQueens` (last four of 4×13 are Aces); `TopsFirst_SpiderEndsOnKings` is false for runs stored King-at-bottom — assert the actual last eight entries of 8×13 piles equal the pile bottoms; `StandardDeck_HasEveryCardOnce`.
- [ ] Implement. Checkpoint.

### Task 3: The tower, pure

**Files:** Create the value structs, `IWinShow.cs`, `ShowEasing.cs`, `TowerShow.cs`, `WinShowFactory.cs`; test `Assets/Tests/EditMode/WinShowPoseTests.cs`.

**Interfaces:** Produces
```csharp
public interface IWinShow
{
    float Duration { get; }          // the panel opens here
    float ScrimAlpha { get; }
    IReadOnlyList<ShowSound> Sounds { get; }   // ordered by time
    float LaunchTime(int flyer);     // non-decreasing in flyer
    CardPose CardAt(int flyer, float time);
    EmblemPose EmblemAt(float time); // alpha 0 when there is none
    void AddLight(float time, List<Spark> behindCards, List<Spark> inFrontOfCards);
}
```
`CardPose(Vector2 Position, float Angle, float Scale, float Alpha, bool IsRaised)` with `CardPose.Hidden`; angles are degrees, counter-clockwise; `IsRaised` draws the card above settled ones. `EmblemPose(Vector2 Position, float Scale, float Alpha)`. `Spark(SparkShape Shape, Vector2 Position, Vector2 Size, float Angle, Color Color)`. `ShowSound(float Time, string Key)`. Show constructors take `(IReadOnlyList<FlyerStart> flyers, int seed)`; `WinShowFactory.Create(WinShowKind kind, IReadOnlyList<FlyerStart> flyers, int seed)`.

Values: the spec's section 4 tower table. Not in the table, from the mockup: sideways bend `(rand − 0.5)·520·sin(πu)`; tilt `(rand − 0.5)·3 rad·(1 − v)·2 sin(πu)`; light sweep 880×320 from y −740 to +360, alpha 0.75; glow radius 620 at (0, 60), alpha `sin(π·clamp((t − 4.5)/0.7))`; emblem scale 0.8→1, alpha over the first half of 4.56–4.8; the tower shrinks about y −210.

- [ ] Tests over every kind the factory makes: `SameSeed_SamePoses`; `CardsWaitForTheirLaunch` (hidden before `LaunchTime`); `NothingIsLeftAtTheEnd` (every card's alpha 0 at `Duration`); `LightDiesAfterTheEnd` (no sparks or glow at `Duration + 1.5`); `LaunchTimes_NeverGoBack`. Tower only: `Tower_WhenBuilt_IsInsideTheScreenAndNothingSharesASpot` at t = 3.5 (52 distinct positions, every card's rect inside ±540×±960); `Tower_Sounds_OnePerRow` (9, ordered).
- [ ] Implement. Checkpoint.

### Task 4: The stage

**Files:** Create `SparkGraphic.cs`, `FlyerCardView.cs`, `EmblemView.cs`, `WinCelebrationStage.cs`, `Assets/Scripts/Component/AssemblyInfo.cs` (`InternalsVisibleTo("Tests.EditMode")`), the two PNGs, `WinLight.mat` (`Mobile/Particles/Additive`), `WinFlyerCard.prefab`, `WinEmblem.prefab`; modify `IngameShell.prefab`; test `Assets/Tests/EditMode/WinCelebrationStageTests.cs`.

**Interfaces:** Produces on `WinCelebrationStage`
- `void ApplySpriteSet(CardSpriteSet set)`
- `Observable<string> OnSound` (audio keys)
- `UniTask PlayAsync(WinShowKind kind, IReadOnlyList<IReadOnlyList<UICard>> foundationPiles, CancellationToken ct)` — completes at `Duration` or on skip, leaving the end pose up; an empty list means a board game
- `bool IsUp`, `RectTransform HeldEmblem` (null when the show has none), `void HideEmblem()`
- `UniTask LiftAsync(CancellationToken ct)` — 0.35 s fade, stage alpha `(1 − u)²` so the table never brightens while the panel's scrim comes in; a still-shown emblem grows to 1.25
- `void Clear()`, `void Skip()`, `internal void Advance(float deltaTime)` (called by `Update`)
- Inspector: `WinShowKind forcedShow` (None = as asked), three play-mode `[Button]` previews

Prefab: `WinStageCanvas` (inactive; Canvas order 5, same camera, plane distance, scaler and shader channels as `PanelCanvas`; GraphicRaycaster; CanvasGroup; `WinCelebrationStage`; `BackButtonLayer` → `Skip`), children in order: `Scrim` (#04120E), `LightBehind`, `Cards`, `LightFront`, `Emblem` (`WinEmblem`), `TapCatcher` (`NonDrawingGraphic` + Button without transition → `Skip`). `WinEmblem`: `Fill` (#143129 behind the mark's spade-shaped hole) + `Mark` (`brand_mark`), 214.3×300, CanvasGroup.

- [ ] Tests on the instantiated prefab, driven through `Advance`: `Skip_InTheFirstMoment_IsIgnored` (0.3 s), `Skip_Later_EndsTheShow` (0.5 s; no further sounds), `PlaysToTheEnd`, `AfterTheEnd_OnlyScrimAndEmblemStay` (held 2 s), `Cancel_TakesTheStageDownAtOnce`, `Advance_HidesLaunchedCardsAgain`, `ScrimChange_NeverBrightensTheTable` (for each show's scrim, transmittance of stage × panel scrim is non-increasing over 0–0.35 s). Prefab test: canvas order 5 between 0 and 10, child order, no raycast target except the catcher.
- [ ] Implement, build the prefab through a preview-safe snippet (`PrefabUtility.LoadPrefabContents`). Checkpoint.

### Task 5: The panel's opening

**Files:** Create `PanelBurst.cs`, `PanelEntrance.cs`, `EmblemLanding.cs`; modify `WinPanelView.cs`, `DailyWinPanelView.cs`, `WinPanel.prefab`, `DailyResultsPanel.prefab`; test `Assets/Tests/EditMode/PanelEntranceTests.cs`.

**Interfaces:** Produces `PanelEntrance.Play(bool emblemLands)`, `bool PanelEntrance.IsOpening`, `internal void Advance(float)`; `EmblemLanding.Play(RectTransform from)`; `WinPanelView.PlayEntrance(RectTransform heldEmblem)`; `DailyWinPanelView.PlayEntrance()`. `Show` on both views stays as it is, so the Lobby's use does not change.

Prefab: in each panel, `Burst` (`SparkGraphic`, default material, no raycast) as an added child between `Sheet/Scrim` and `Sheet/Safe`; CanvasGroup on `Sheet/Safe/Card`; `PanelEntrance` on the root. WinPanel only: `EmblemFlight` (`WinEmblem` instance, inactive) as the root's last child, `EmblemLanding` on the root targeting `Content/Icon`.

Values: scale 0.94→1 cubic-out with an emblem, 0.82→1 back-out without. Burst: 70 pieces from (0, 30), speed 900–2400, drag 2.1, gravity 620, size 26–52, life 1.5–2.3 s, last 0.5 s fading; colours #F2BD3A, #F7EFDC, #E25449.

- [ ] Tests: `WhileOpening_ButtonsTakeNoTaps` then they do at 0.38 s; `Hide_InTheMiddle_LeavesThePanelAtRest` (next plain `Show` is fully opaque at scale 1, icon visible); `EmblemFlight_EndsOnTheIcon`; `TriggerLobby_WhileOpening_DoesNothing` (both views); `Burst_IsBetweenScrimAndCard` (both prefabs); `WithoutPlay_NothingMoves` (Lobby path).
- [ ] Implement. Checkpoint.

### Task 6: One entry for both presenters

**Files:** Modify `IngameShellView.cs`, `IngameComponent.cs`, `CardMoveAnimator.cs`, `PausePanelView.cs`, `IngamePresenter.cs`, `BoardPresenter.cs`, `ShellFlowController.cs`, `IngameShell.prefab`.

**Interfaces:** Produces
- `UniTask IngameShellView.CelebrateWinAsync(WinShowKind show, IReadOnlyList<IReadOnlyList<UICard>> foundationPiles, UniTask<Action> openPanel, CancellationToken ct)` — never throws for a cancel; `openPanel` yields the call that opens the panel, or null when there is none
- `Observable<string> IngameShellView.OnWinSoundObservable()`, `void IngameShellView.ApplySpriteSet(CardSpriteSet set)`
- `IngameComponent.GetFoundationPiles()`, `UniTask IngameComponent.WaitForCardsToLandAsync(CancellationToken ct)`, `bool CardMoveAnimator.IsAnimating`, `bool PausePanelView.IsOpen`

- [ ] `CelebrateWinAsync`: wait while Pause is open → `PlayAsync` (an exception other than a cancel is logged and the panel still opens, as today) → await `openPanel` with the token attached → open → panel sound → `LiftAsync`; `finally` clears the stage.
- [ ] `ShowWinPanel` hands `HeldEmblem` to `PlayEntrance` and then `HideEmblem()`; `ShowDailyWinPanel` calls `PlayEntrance()` and leaves the emblem to fade with the stage. Both work with no stage up.
- [ ] Presenters: `PrepareWinPanelAsync` / `PrepareDailyWinPanelAsync` return `UniTask<Action>` and start at the win instant; values are read before their first await.
- [ ] `ShellFlowController.Wire` plays `OnWinSoundObservable` keys.
- [ ] Checkpoint, then **play check of the spec's first step** with the tower forced: Klondike win → emblem lands on the icon, burst stays behind the card. If either cannot be made to work, stop and report to the owner.
- [ ] Play: Spider, Pyramid, Daily.

### Task 7: Carousel

**Files:** Create `CarouselShow.cs`; extend `WinShowFactory`, `WinShowPoseTests`.

Values: the spec's carousel table. From the mockup: positive spin turns clockwise on screen; first card of each ring at the top; spin clock `t + 2.4·c²` with `c = clamp((t − 4.05)/0.6)`; cards end at 0.38 of their ring scale; glow behind radius 620, alpha `0.35·clamp((t − 1)/1.5) + 0.5·c³`, gone 0.5 s after the end; front glow radius 700, `0.9·sin(π·clamp((t − 4.35)/0.7))`; emblem scale `0.72·backOut·(1 + 0.25·c³)`.

- [ ] Tests: the shared ones, plus `Carousel_WhenFormed_IsInsideTheScreenAndNothingSharesASpot` (t = 3.5) and `Carousel_Sounds_OnePerRing` (3).
- [ ] Implement, checkpoint, play once.

### Task 8: Fireworks

**Files:** Create `FireworksShow.cs`; extend `WinShowFactory`, `WinShowPoseTests`.

Values: the spec's fireworks table. From the mockup: flight cubic-out with a `90·sin(πu)` arc and up to ±2.5 rad of spin, scale →0.72, glow radius 150 behind a flying card; flash 0.28 s, radius 120→372; spark speed 430–1050 (last twelve 560–1320), drag 2.9, ×1.35, gravity 300, fading over the last 55 %.

- [ ] Tests: the shared ones, plus `Fireworks_LastTwelveBurstTogether` (hidden from 3.95 s, visible just before), `Fireworks_BurstSounds_AreAtLeast150MsApart`, `Fireworks_HasNoEmblem`.
- [ ] Implement, checkpoint, play once.

### Task 9: Order, sounds, old show out

**Files:** Modify `AudioCatalog.cs`, `AudioDatabase.asset`, both presenters (`IWinShowService`), `Ingame.unity`, `WinPanel.prefab`, `IngameComponent.cs`, `IngameShellView.cs`, `CardMoveAnimator.cs`, `PanelPrefabTests.cs`, `PanelWiringTests.cs`, `SceneWiringTests.cs`; delete `WinCascadeAnimator`, `WinEffectView`, `WinConfettiBuilder`, `WinConfetti.prefab`, `WinConfetti.mat`.

**Interfaces:** `AudioCatalog.Win`: `RowPlaced "win.row_placed"` (card-place-2, 0.6), `RingClosed "win.ring_closed"` (card-fan-1, 0.6), `CardBurst "win.card_burst"` (card-slide-5 + 6, sequential, 0.5), `Finale "win.finale"` (card-shuffle, 0.8), `PanelOpen "win.panel_open"` (open_001, 0.8).

- [ ] Test `AudioDatabase_HasEveryWinSound`.
- [ ] Strip the two components and the confetti from `Ingame.unity` and `WinPanel.prefab`, save, and only then delete the scripts and assets, so no MISSING SCRIPT is left behind.
- [ ] Baselines changed on purpose: the win panel has no `ParticleSystem`; IngameShell's unbound list loses `IngameComponent.winCascadeAnimator` and `IngameShellView.winEffectView`; Ingame's calls gain `WinCelebrationStage.Skip` twice.
- [ ] `CardMoveAnimator.AnimateMove` back to one overload.
- [ ] Checkpoint.

### Task 10: Whole-feature check

- [ ] Real wins: Klondike (`tools/store-shots/snippets/win.cs`), Spider and Pyramid from a one-move-from-win state, Daily. All three shows.
- [ ] Skip by tap and by Back; Pause open during auto-complete; New Game right after the panel; Plain skin; 1080×2400 and a wide window; `uloop get-logs --log-type Error` clean.
- [ ] Compare frames at fixed times with the mockup's.
- [ ] Code review, fixes, full EditMode run.
