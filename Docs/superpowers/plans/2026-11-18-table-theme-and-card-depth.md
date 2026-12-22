# Table Theme + Card Depth Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the flat teal table with a selectable, Addressables-loaded table theme (baked PNG default + remote UI-shader variant), and give every card a soft drop shadow and a drag "lift".

**Architecture:** A table-theme stack mirrors the card-skin stack layer for layer (Model id → Data catalog/asset → Gateway Addressables loader → Service with persisted selection and startup default → `TableBackgroundView` + Settings section). Card depth is a `Shadow` child inside `Card.prefab` plus a lift pose applied by `UICardsController` during drags; a pure `CardLiftPose` function holds the numbers so they're unit-testable.

**Tech Stack:** Unity 6000.3.15f1 (built-in RP, uGUI), VContainer, R3, UniTask, Addressables 2.4.1, NUnit EditMode, NaughtyAttributes.

**Spec:** `Docs/superpowers/specs/2026-11-18-table-theme-and-card-depth-design.md` (approved 2026-11-18). Read it first.

## Global Constraints

- Branch: new worktree on `feat/table-theme-card-depth`, cut from `fix/skin-offline-default` (PR #120, stacked on #113 — the Addressables groups and the startup-default rule live there). Rebase onto `main` once #113/#120 merge. Commit this plan and the spec as the branch's first commit.
- Theme ids: `felt-green` (default, PNG, group `Tables-Local`), `felt-green-shader` (shader, group `Tables-Remote`).
- Mockup C colors: center `#2f7466`, mid `#22574d`, edge `#173d36`; ellipse 85% × 65% of the screen, centered at (50%, 38%) from top. Noise at about **half** the mockup's 0.22 overlay strength.
- Empty-slot look: stroke white α≈0.22 (1.5 px at 1080 ref), fill black α≈0.10, rounded.
- Lift: scale 1.05, tilt −2° (single-card drags only), lift-in ≈80 ms, lift-out immediate.
- Preference key: `table_theme.selected_id`. Localization key: `ui.settings.table` (en "Table", ko "테이블").
- CLAUDE.md applies: services use ctor injection, Components/Presenters `[Inject]`; immutable `IEquatable` models; R3 subscriptions `.AddTo(...)`; minimal "why" comments, one-line XML summaries; CRLF; principle 11 (only the startup boundary may substitute the default).
- Scene/prefab/asset edits go through a live Editor (`uloop execute-dynamic-code` or `unity command script eval`), never hand-edited YAML. With no Editor open, `unity test D:\Repo\<worktree> --editor-version 6000.3.15f1 --mode EditMode` runs tests headless (it refuses a project that's open in an Editor).

## Review Focus

1. **Focus loss mid-drag** (alt-tab, notification shade) → `AbortLingeringDrag` path: every card returns unlifted and unrotated. Owner: Task 8 (play-mode check 8.6).
2. **Saved shader theme with the remote bundle unreachable at cold start** → default PNG shows, preference kept, online relaunch restores the shader theme. Owner: Task 2 (unit) + Task 9 (device/“Use Existing Build”).
3. **Long Spider run (≥6 cards) dragged** → stays aligned, no tilt, all shadows lifted, none left lifted after drop. Owner: Task 8 (`CardLiftPose` test + play check).
4. **Theme switched in Settings mid-game** → background swaps live, no card/state change, persists across restart. Owner: Task 6 (play check 6.5).
5. **Shader theme on WebGL / Android player** → no pink table (shader in the remote bundle, not stripped). Owner: Task 9.

---

### Task 1: Table theme model + data types

**Files:**
- Create: `Assets/Scripts/Model/Table/TableThemeId.cs`
- Create: `Assets/Scripts/Data/Table/TableThemeAsset.cs`, `TableThemeAssetReference.cs`, `TableThemeCatalogEntry.cs`, `TableThemeInfo.cs`, `ITableThemeCatalog.cs`, `TableThemeCatalogLookup.cs`, `TableThemeCatalogAsset.cs`
- Test: `Assets/Tests/EditMode/TableThemeIdTests.cs`, `TableThemeCatalogLookupTests.cs`

**Interfaces:**
- Produces:
  - `Model.Table.TableThemeId` — `readonly struct`, same shape as `Model.Skin.SkinId` (`Value`, `IsEmpty`, ordinal `Equals`/`GetHashCode`, `ToString`).
  - `Data.Table.TableThemeAsset : ScriptableObject` — `[CreateAssetMenu(menuName = "Solitaire/Table/Theme")]`; `Sprite Background`, `Material Material` (null = default UI material), `Color Tint` (default white).
  - `TableThemeAssetReference : AssetReferenceT<TableThemeAsset>` (ctor `(string guid)`).
  - `TableThemeCatalogEntry` (`[Serializable]`, ctor `(string id, string displayNameKey, Sprite thumbnail, TableThemeAssetReference assetRef)`, `Id`, `DisplayNameKey`, `Thumbnail`, `AssetRef`, `ToInfo()`).
  - `TableThemeInfo` — immutable, `IEquatable`, fields `Id`, `DisplayNameKey`, `Thumbnail` (equality as `SkinInfo`).
  - `ITableThemeCatalog { IReadOnlyList<TableThemeInfo> Themes; bool TryGet(TableThemeId, out TableThemeCatalogEntry); bool Contains(TableThemeId); }`
  - `TableThemeCatalogLookup` and `TableThemeCatalogAsset` (`menuName = "Solitaire/Table/Catalog"`) — mirror `SkinCatalogLookup` / `SkinCatalogAsset` (duplicate id → warning, first wins).

- [ ] **1.1** Write `TableThemeIdTests` and `TableThemeCatalogLookupTests` by mirroring `SkinIdTests.cs` and `SkinCatalogLookupTests.cs` case for case (rename types/ids; duplicate-id case expects `LogAssert.Expect(LogType.Warning, new Regex("Duplicate table theme id"))`).
- [ ] **1.2** Run EditMode tests → compile failure (types missing).
- [ ] **1.3** Implement the types above, mirroring the skin files in `Assets/Scripts/Model/Skin` and `Assets/Scripts/Data/Skin`. Warning text: `[TableThemeCatalog] Duplicate table theme id detected: '{key}'`.
- [ ] **1.4** Run EditMode tests → new tests PASS, suite green.
- [ ] **1.5** Commit `feat(table): add table theme model and catalog types`.

### Task 2: Gateway + service with startup default

**Files:**
- Create: `Assets/Scripts/Gateway/Table/ITableThemeAssetGateway.cs`, `AddressableTableThemeAssetGateway.cs`
- Create: `Assets/Scripts/Service/TableThemeService/ITableThemeService.cs`, `TableThemeService.cs`, `ITableThemePreferenceStore.cs`, `PlayerPrefsTableThemePreferenceStore.cs`
- Test: `Assets/Tests/EditMode/TableThemeServiceTests.cs`, `FakeTableThemeAssetGateway.cs`, `FakeTableThemeCatalog.cs`, `InMemoryTableThemePreferenceStore.cs`

**Interfaces:**
- Consumes: Task 1 types.
- Produces:
  - `ITableThemeAssetGateway { UniTask<TableThemeAsset> LoadAsync(TableThemeAssetReference); void Release(TableThemeAssetReference); }` — `AddressableTableThemeAssetGateway` copies `AddressableSkinAssetGateway`'s handle-cache / release-on-failure idiom.
  - `ITableThemeService { IReadOnlyList<TableThemeInfo> AvailableThemes; ReadOnlyReactiveProperty<TableThemeId> CurrentThemeId; ReadOnlyReactiveProperty<TableThemeAsset> CurrentTheme; UniTask InitializeAsync(); UniTask SelectThemeAsync(TableThemeId id); }`
  - `TableThemeService.DefaultThemeId = new TableThemeId("felt-green")`; ctor `(ITableThemeCatalog, ITableThemeAssetGateway, ITableThemePreferenceStore)`; `IDisposable`.

- [ ] **2.1** Write test doubles mirroring `FakeSkinAssetGateway` (with its `Failing` set), `FakeSkinCatalog`, `InMemorySkinPreferenceStore`. Write `TableThemeServiceTests` mirroring every case in `SkinServiceTests.cs` (ids `felt-green` / `felt-green-shader`, refs `"felt-green-guid"` / `"felt-green-shader-guid"`), including the four startup/select-failure cases, plus:
  - `SelectTheme_RapidSelections_EndOnLastRequested` — select shader then green without awaiting between; after both complete `CurrentThemeId == felt-green` and `prefs.TryLoad` returns `felt-green`.
- [ ] **2.2** Run → compile failure.
- [ ] **2.3** Implement gateway, preference store (key `table_theme.selected_id`) and `TableThemeService` by mirroring `SkinService` *as of PR #120* — same apply gate, load-before-release, unknown-saved-id warning (`not in catalog`), saved-theme-fails-at-init warning (`failed to load`) + default + keep preference, default failure propagates.
- [ ] **2.4** Run → all PASS.
- [ ] **2.5** Commit `feat(table): add table theme gateway and service`.

### Task 3: Bake the PNG art (felt, shadow, slot)

**Files:**
- Create: `Assets/Scripts/Editor/Tools/TableArtBaker.cs` (Editor asmdef)
- Create (output): `Assets/Sprites/Table/felt_green.png`, `Assets/Sprites/UI/card_shadow.png`, `Assets/Sprites/UI/pile_slot.png`

**Interfaces:**
- Produces: three sprites at the paths above; menu `Tools/Solitaire/Bake Table Art`.

- [ ] **3.1** Implement `TableArtBaker` with one `[MenuItem("Tools/Solitaire/Bake Table Art")]` that writes all three PNGs via `Texture2D.EncodeToPNG`, then sets importer settings:
  - `felt_green.png` 540×960: per pixel, `d = length((uv − (0.5, 0.62)) / (0.85, 0.65))` (uv origin bottom-left, so 38% from top = 0.62); color = lerp(center→mid, smoothstep(0, 0.55, d)) then lerp(→edge, smoothstep(0.55, 1.0, d)); add per-pixel hash noise in ±(0.11 × 0.5) luminance overlay. Importer: Sprite, bilinear, no mipmaps, compression None (gradient banding check comes in 3.3).
  - `card_shadow.png` 64×64: black rounded rect (radius 10) blurred ≈6 px, alpha peak 1 (tinted at use). Importer: Sprite, 9-slice border 24 on all sides.
  - `pile_slot.png` 64×64: rounded rect radius 10, 2 px white stroke α 1, fill black α 0.45 (tinted to the spec's α at use via Image color). Importer: Sprite, 9-slice border 16.
- [ ] **3.2** Run the menu item in the live Editor (`uloop execute-dynamic-code` → `EditorApplication.ExecuteMenuItem("Tools/Solitaire/Bake Table Art")`); confirm the three files + `.meta` exist.
- [ ] **3.3** `uloop screenshot` the PNG in an Image at 1080×1920: no visible banding; noise only visible up close. Adjust constants if not; re-bake.
- [ ] **3.4** Add `card_shadow.png` and `pile_slot.png` to `Assets/Sprites/UI/UI.spriteatlasv2`.
- [ ] **3.5** Commit `feat(table): bake felt, card shadow and pile slot art`.

### Task 4: Table felt UI shader + material

**Files:**
- Create: `Assets/Shaders/UI/TableFelt.shader`, `Assets/Materials/Table/TableFelt_Green.mat`

**Interfaces:**
- Produces: shader `Solitaire/UI/TableFelt` with properties `_CenterColor`, `_MidColor`, `_EdgeColor`, `_Center (Vector, xy)`, `_Radius (Vector, xy)`, `_MidStop (Range 0–1, 0.55)`, `_NoiseStrength (Range 0–0.3, 0.055)`, `_NoiseScale (Float, 540)`, plus the UI-Default stencil/clip block.

- [ ] **4.1** Write the shader starting from Unity's built-in `UI/Default` (stencil props, `_ClipRect`, `UNITY_UI_CLIP_RECT`, `UNITY_UI_ALPHACLIP` intact; check against UnityCsReference/builtin shaders for 6000.3). Fragment = the same formula as Task 3 with a cheap hash noise on `floor(uv × _NoiseScale)`; multiply by vertex color.
- [ ] **4.2** Create `TableFelt_Green.mat` with mockup C values (center (0.5, 0.62), radius (0.85, 0.65)).
- [ ] **4.3** Side-by-side `uloop screenshot`: Image+PNG vs Image+material at 1080×1920. Should be near-identical; tune material only.
- [ ] **4.4** Commit `feat(table): add TableFelt UI shader and material`.

### Task 5: Theme assets, catalog, Addressables groups, DI wiring

**Files:**
- Create: `Assets/ScriptableObjects/Table/Table_FeltGreen.asset`, `Table_FeltGreenShader.asset`, `TableThemeCatalog.asset`; thumbnails `Assets/Sprites/Table/thumb_felt_green.png`, `thumb_felt_green_shader.png` (downscaled bakes, 128×228)
- Create: `Assets/AddressableAssetsData/AssetGroups/Tables-Local.asset`, `Tables-Remote.asset` (+ schemas)
- Modify: `Assets/Scripts/App/AppLifetimeScope.cs` (~L46 field, ~L125–135 registrations), `Assets/Scripts/App/AppPresenter.cs` (~L29–39), App scene/prefab holding `AppLifetimeScope`

**Interfaces:**
- Consumes: Tasks 1–4.
- Produces: `ITableThemeService` resolvable at App scope, initialized before the first `NavigateAsync`.

- [ ] **5.1** Create the two theme assets (`felt-green`: Background = `felt_green`, Material none; `felt-green-shader`: Background = `Assets/Sprites/UI/Square64.png` (white), Material = `TableFelt_Green`) and the catalog with both entries (display keys `table.felt_green`, `table.felt_green_shader`; thumbnails stay plain references, not Addressable).
- [ ] **5.2** Create groups `Tables-Local` and `Tables-Remote` by duplicating the `Skins-Local` / `Skins-Remote` schema settings (same profile Build/Load paths, AppendHash, CRC, cache). Mark `Table_FeltGreen.asset` addressable in Local, `Table_FeltGreenShader.asset` in Remote (shader + material pulled in as its dependencies).
- [ ] **5.3** `AppLifetimeScope`: `[Header("Table")] [SerializeField] private TableThemeCatalogAsset tableThemeCatalog;` with the same missing-reference throw as the skin block; register instance as `ITableThemeCatalog`, gateway, store, service (Singleton). Wire the field in the scene.
- [ ] **5.4** `AppPresenter`: `[Inject] ITableThemeService TableThemeService`; `await TableThemeService.InitializeAsync()` right after the skin init, in its own try/catch + `Debug.LogException` (same boundary comment as skin).
- [ ] **5.5** Compile; run EditMode suite → green.
- [ ] **5.6** Commit `feat(table): register table themes and add Addressables groups`.

### Task 6: Apply the theme to the table + Settings section

**Files:**
- Create: `Assets/Scripts/Component/Table/TableBackgroundView.cs`, `TableThemeSelectView.cs`, `TableThemeTileView.cs`; prefab `Assets/Prefabs/Table/TableThemeTile.prefab` (variant of `Assets/Prefabs/Skin/SkinTile.prefab` with `SkinTileView` removed, `TableThemeTileView` added)
- Modify: `Assets/Prefabs/InGame/IngameShell.prefab` (`Board` object, ~L11960), `Assets/Prefabs/UI/SettingPanel.prefab` (row next to `SkinRow` ~L5096), `Assets/Scripts/Component/Settings/SettingPanelView.cs`, string tables (`ui.settings.table` en/ko)

**Interfaces:**
- Consumes: `ITableThemeService` (Task 2), assets (Task 5).
- Produces:
  - `TableBackgroundView : ComponentBase` — `[SerializeField] Image target`; `[Inject] ITableThemeService`; subscribes `CurrentTheme.Where(t => t != null)` → sets `target.sprite`, `target.material`, `target.color`.
  - `TableThemeSelectView` / `TableThemeTileView` — same public surface as `SkinSelectView` / `SkinTileView` with `TableThemeInfo` / `TableThemeId` (`Build`, `SetSelected`, `OnThemeSelectedObservable()`, `OnClickedObservable()`).

- [ ] **6.1** Implement the three components (mirror the skin views; no shared base — skin UI stays untouched).
- [ ] **6.2** Add `TableBackgroundView` to `Board`; set its Image color to white (the tint now comes from the theme). Leave the prefab's sprite as-is: it's never shown once init has run.
- [ ] **6.3** Settings: add a `TableRow` beside `SkinRow` (label bound to `ui.settings.table`), a `TableThemeSelectView` with the tile variant. In `SettingPanelView` add `[SerializeField] TableThemeSelectView tableThemeSelectView`, `[Inject] ITableThemeService`, and the same three wiring blocks the skin section has (tap → click SFX + `SelectThemeAsync(id).Forget()`, `CurrentThemeId` → `SetSelected`, `Show()` → `Build` + `SetSelected`).
- [ ] **6.4** Add `ui.settings.table` to the UI string table: en "Table", ko "테이블".
- [ ] **6.5** Play-mode check (Review Focus 4): Klondike, Spider, Pyramid, TriPeaks all show the felt; switch theme in Settings mid-game → swaps live, game state unchanged; stop/replay → selection persisted. Screenshot before/after.
- [ ] **6.6** Compile + EditMode suite green. Commit `feat(table): apply table theme and add settings selector`.

### Task 7: Card drop shadow + pile slot look

**Files:**
- Modify: `Assets/Prefabs/InGame/Card.prefab`, `Assets/Prefabs/InGame/PlaceHolder.prefab`, `Assets/Scripts/Component/Card/UICard.cs`

**Interfaces:**
- Produces: `UICard` serialized `RectTransform shadowRect` (the new `Anchor/Shadow`), used by Task 8.

- [ ] **7.1** In `Card.prefab` add `Shadow` as **first child of `Anchor`** (renders behind Back/Front): Image `card_shadow`, Sliced, raycastTarget off, color black α 0.5, stretch anchors, offsets ≈ −16 px all sides (sizeDelta 32,32), anchoredPosition (0, −6).
- [ ] **7.2** `UICard`: add `[SerializeField] private RectTransform shadowRect;` and wire it in the prefab.
- [ ] **7.3** `PlaceHolder.prefab`: swap its `highlight.png` Image (both occurrences ~L68, ~L145) to `pile_slot`, Sliced, color white α 0.22 for the stroke look; keep `highlight.png` untouched (`Card.prefab` also uses it).
- [ ] **7.4** Play-mode screenshot: tableau overlaps show each card's shadow falling on the one below; ghost move/hint cards also have shadows; Pyramid/TriPeaks covered-card `Cover` still dims correctly.
- [ ] **7.5** Compile + suite green. Commit `feat(card): add soft drop shadow and pile slot style`.

### Task 8: Drag lift

**Files:**
- Create: `Assets/Scripts/Component/Card/CardLiftPose.cs`
- Modify: `Assets/Scripts/Component/Card/UICard.cs`, `Assets/Scripts/Component/Card/UICardsController.cs` (`OnBeginDrag` ~L476–486, `OnEndDrag` ~L512–527, `AbortLingeringDrag` ~L533–569)
- Test: `Assets/Tests/EditMode/CardLiftPoseTests.cs`

**Interfaces:**
- Consumes: `shadowRect` (Task 7).
- Produces:
  - `readonly struct CardLiftPose { float Scale; float AngleZ; Vector2 ShadowOffset; static CardLiftPose Rest(Vector2 restShadowOffset); static CardLiftPose Lifted(bool tilt, float liftScale, float liftAngle, Vector2 liftedShadowOffset); }` — `Rest` = scale 1, angle 0.
  - `UICard.BeginLift(bool isLead, bool tilt)` — tweens to `Lifted` over `liftDuration`; only the lead applies scale/angle to its root, every card moves its shadow. `UICard.EndLiftImmediate()` — cancels the tween, snaps root scale 1 / rotation 0 and shadow to rest.
  - Serialized on `UICard`: `liftScale = 1.05f`, `liftAngle = -2f`, `liftDuration = 0.08f`, `restShadowOffset = (0, -6)`, `liftedShadowOffset = (0, -14)`.

- [ ] **8.1** Write `CardLiftPoseTests`:
  - `Rest_HasUnitScaleAndNoAngle` — `Scale == 1`, `AngleZ == 0`, `ShadowOffset == (0,-6)`.
  - `Lifted_SingleCard_TiltsAndScales` — `Lifted(true, 1.05f, -2f, (0,-14))` → `1.05`, `-2`, `(0,-14)`.
  - `Lifted_Run_ScalesWithoutTilt` — `tilt: false` → `AngleZ == 0`, `Scale == 1.05` (Review Focus 3).
- [ ] **8.2** Run → compile failure.
- [ ] **8.3** Implement `CardLiftPose`, then `BeginLift` / `EndLiftImmediate` on `UICard` (one `CancellationTokenSource` per card; tween with `UniTask.Yield` like `ShakeAsync`; cancel on destroy).
- [ ] **8.4** `UICardsController`: in `OnBeginDrag`, after the reparent loop, call `activeDragStack[i].Card.BeginLift(isLead: i == 0, tilt: activeDragStack.Count == 1)`. In `OnEndDrag` call `EndLiftImmediate()` on every stack card **first**, before `RestoreToDragStartPosition` and before clearing. In `AbortLingeringDrag` do the same before its restore loop, including the lead-only fallback card.
- [ ] **8.5** Run tests → PASS; suite green.
- [ ] **8.6** Play-mode checks: single card lifts and tilts; 6-card Spider run lifts rigidly with no tilt (Review Focus 3); valid drop, invalid drop (shake still restores position), and focus-loss mid-drag via `AbortLingeringDrag` (Review Focus 1) all leave every card at scale 1 / rotation 0 with resting shadow; stock/waste taps unaffected.
- [ ] **8.7** Commit `feat(card): lift cards while dragging`.

### Task 9: Remote verification + docs

**Files:**
- Modify: the remote-content operations doc, not in this public mirror (groups table §3.1, verification table §6)
- Modify: `Docs/superpowers/specs/2026-11-18-table-theme-and-card-depth-design.md` (status → implemented, note any tuned values)

- [ ] **9.1** Addressables "New Build" for the current target; confirm `ServerData/<target>/` has a `tables-remote` bundle and the shader is inside it or a dependency bundle (check the build layout report).
- [ ] **9.2** Play Mode Script "Use Existing Build": select `felt-green-shader` → renders, no pink (Review Focus 5). Then point the remote load path at an unreachable host (or go offline after clearing `Caching`), cold start → default PNG shows, one Addressables Error + one `[TableThemeService] … failed to load` warning; restore the path → shader theme returns (Review Focus 2).
- [ ] **9.3** If an Android or WebGL build is available, repeat 9.2's first half on it; otherwise record it as not verified.
- [ ] **9.4** Docs: add `Tables-Local` / `Tables-Remote` to §3.1's group block and a row to §6 for the shader-theme check; mark the spec implemented with final tuned values.
- [ ] **9.5** Full EditMode run (`unity test … --mode EditMode`, or `uloop run-tests` with the Editor open) → 0 failures. Commit `docs(table): record table theme delivery and checks`.
