# Table Theme + Card Depth — Design

Date: 2026-11-18 · Status: implemented (2026-11-19) — see "Final implemented values" at the end

## Intent

The live app reads as a prototype. Target feel is "clean like Microsoft Solitaire Collection /
Netflix Solitaire" (feel only — no copying their art, backgrounds or icons). The user chose to
start with the **in-game** experience, and within it with the **table background + card depth**,
because it changes every game screen without touching card art (card-face redesign is shelved,
see memory `project-card-face-redesign`).

A second, explicit goal: the shader-based table theme ships through a **remote Addressables
group** so the team can exercise remote content delivery end-to-end (same path the remote
"Plain" card skin uses today, `ServerData/`).

## Goals

1. Replace the flat teal table with mockup **C**: green radial gradient + vignette + a *very
   faint* felt noise (about half the mockup's strength; noise also hides gradient banding).
2. Two table themes, selectable in **Settings** (new section, separate from card skins):
   - `felt-green` — baked PNG, **default**, Addressables **local** group.
   - `felt-green-shader` — UI shader + material, Addressables **remote** group (the test case).
   Both should look near-identical; the difference is delivery, not design.
3. Soft drop shadow under every card (front and back), all games (Klondike, Spider, Easthaven,
   Pyramid, TriPeaks, plus move/hint ghost cards).
4. Drag "lift": picked-up card (and the stack riding on it) scales up slightly, tilts, and its
   shadow grows; settles back on drop.
5. Empty pile slots: translucent rounded slot instead of the current grey outline.

## Non-goals

- Card face art (shelved). HUD bars, lobby, win panel (next pieces of the polish track).
- More themes (e.g. deep blue) — the system must make adding one a data-only change, but none
  ship now.
- Matching card-back color to theme.

## Anti-goals (a failure even if it "works")

- Texture that reads as dirty/noisy at arm's length — "clean" beats "realistic felt".
- Pink/magenta table when the remote shader theme loads (shader missing from bundle / stripped).
- Any change to card layout, hit areas, drag/tap rules, or game logic.
- Breaking the live card-skin flow (selection, persistence, remote Plain skin).

## Constraints (from the codebase)

- Built-in render pipeline (no URP in `Packages/manifest.json`); UI canvases on a 1080×1920
  reference (#118).
- Table today: `Board` Image in `Assets/Prefabs/InGame/IngameShell.prefab` (~line 11960) —
  `Square64` sprite tinted `(0.125, 0.306, 0.290)`. IngameShell is in `Ingame.unity`, shared by
  the Klondike-family and Board (Pyramid/TriPeaks) presenters.
- Card prefab `Assets/Prefabs/InGame/Card.prefab`: `Card` → `Anchor` → `Back`, `Front`,
  `Highlight` (glow via `Glow.anim` on a `Shadow` effect — **not** a drop shadow; leave it),
  `Cover` (black 45% = unselectable dim); `Child Anchor` under `Card` holds the next stacked card.
  Used by `KlondikeTable`, `SpiderTable`, `PyramidBoard`, `TriPeaksBoard` prefabs and as
  `CardMoveAnimator.ghostPrefab`.
- Drag lives in `UICard` (`OnBeginDrag` ~L305, veto via subscriber, `OnEndDrag` ~L350);
  `UICardsController` restores orphaned cards when an `OnEndDrag` is lost (~L447, L530).
- Empty-slot visual: `PlaceHolder.prefab` uses `Assets/Sprites/UI/highlight.png`.
- Card-skin stack to mirror: `SkinId` (Model) → `SkinCatalogEntry`/`SkinCatalogAsset`/
  `ISkinCatalog`/`SkinInfo` (Data) → `ISkinAssetGateway`/`AddressableSkinAssetGateway` (Gateway)
  → `ISkinService`/`SkinService`/`ISkinPreferenceStore`/`PlayerPrefsSkinPreferenceStore`
  (Service) → `SkinSelectView`/`SkinTileView` + `SettingPanelView` (Component); registered in
  `AppLifetimeScope` (~L125–135), initialized in `AppPresenter` (boundary try/catch ~L29–36).
  Addressables groups `Skins-Local`, `Skins-Remote`.
- Project rules: immutable Models with `IEquatable`; ctor injection for services, `[Inject]` for
  Components/Presenters; R3 observables; Inspector-first; root-cause fixes, no fallbacks.
- App is live: ship behind a normal release; store screenshots get retaken later (not here).

## Approaches considered

**Background delivery** — user decided **both**:
- *Baked PNG* (default): zero runtime code beyond assigning a sprite; future illustrated themes
  are images anyway. Cost: texture memory (half-res, stretched, is enough — gradient is smooth).
- *UI shader*: resolution-independent, tweakable on the material. Cost: custom UI shader to
  maintain (stencil/clip support, WebGL). Chosen as the **remote** theme to test Addressables.

**Card shadow:**
- *Soft-shadow child Image* — **chosen**. Pre-blurred rounded-rect sprite, 9-sliced, first child
  of `Anchor`, offset down. Works for front/back, falls naturally onto the card below in stacks,
  batches with the UI atlas.
- uGUI `Shadow` effect — rejected: hard-edged duplicate, looks cheap.
- Bake shadow into card sprites — rejected: changes card bounds, breaks skins/layout.

**Theme selection UI:** user chose a **separate Settings section** (not debug-only).

**Code shape for themes** (my call): a **parallel stack mirroring the card-skin stack** rather
than generalizing the live skin code. Reason: skin code is live and tested; a parallel, small
stack carries no regression risk, and the shape stays familiar. Shared pieces are extracted only
where it is mechanical (see "Left to the builder").

## Design

### Model
- `Model.Table.TableThemeId` — readonly struct, same shape as `SkinId`.

### Data
- `Data.Table.TableThemeAsset : ScriptableObject` — `[CreateAssetMenu]`; fields:
  `Sprite background`, `Material material` (null = default UI material), `Color tint`
  (default white). The single thing an Image needs to render a theme.
- `TableThemeAssetReference : AssetReferenceT<TableThemeAsset>` (typed picker, like
  `CardSpriteSetReference`).
- `TableThemeCatalogEntry` (id, displayNameKey, thumbnail, assetRef), `TableThemeInfo`
  (immutable, `IEquatable`), `ITableThemeCatalog`, `TableThemeCatalogAsset` — mirror the skin
  equivalents.

### Gateway
- `ITableThemeAssetGateway` / `AddressableTableThemeAssetGateway` — same load/release/handle-cache
  idiom as `AddressableSkinAssetGateway`.

### Service
- `ITableThemeService` / `TableThemeService` — `AvailableThemes`, `CurrentThemeId`,
  `CurrentTheme` (`ReadOnlyReactiveProperty<TableThemeAsset>`), `InitializeAsync()`,
  `SelectThemeAsync(id)`. Same semantics as `SkinService`: load-new-before-release-old, FIFO
  apply gate, persisted selection, unknown saved id → default with a warning (boundary input).
  Default id `felt-green`.
- **Offline / remote-load failure at startup (user decision, 2026-11-18):** in `InitializeAsync`,
  if loading the *saved* theme throws, log a warning and apply the local default `felt-green`.
  The saved preference is **kept** (not overwritten), so the next online launch restores the
  remote theme. This is the same boundary category as "unknown saved id → default" and lives in
  that one place only. It deliberately diverges from the card-skin policy in
  the remote-content operations doc (not in this public mirror; §1.1 "no failover"). *Resolved:* the card skin
  now follows the same startup rule (`SkinService`), and §1.1 documents both.
  If the default itself fails to load, the exception propagates (that is a build bug, not input).
- `SelectThemeAsync` (user tap in Settings) keeps the explicit-failure policy: exception
  propagates, current theme stays applied, preference not saved.
- `ITableThemePreferenceStore` / `PlayerPrefsTableThemePreferenceStore` (key
  `table_theme.selected_id`).

### App
- `AppLifetimeScope`: serialized `TableThemeCatalogAsset`, registrations mirroring the skin block.
- `AppPresenter`: `InitializeAsync()` for the theme service inside the same boundary try/catch
  pattern as skins (startup must not hang on a remote failure; user can re-pick in Settings).

### Component
- `TableBackgroundView` (on IngameShell's `Board` GameObject): `[Inject] ITableThemeService`;
  subscribes `CurrentTheme` and applies `sprite`, `material`, `color` to its `Image`. Replaces the
  hard-coded tint. One place, covers every game.
- Settings: `TableThemeSelectView` + tile, wired in `SettingPanelView` exactly like the skin
  section (build on open, mirror current id, route taps to `SelectThemeAsync`). New localized
  header + two display-name keys (English, Korean).
- Lift (*my call, revised while planning*): `Anchor` can't carry the lift — the flip clips
  (`Opening`/`Closing` in `Card Controller.controller`) animate `Anchor.m_LocalScale`. So:
  - **Lead card root** (`UICard.rectTransform`) gets the scale (~1.05) and, for a single-card
    drag only, the tilt (~-2°). Riding cards are reparented under the lead's root
    (`UICardsController.OnBeginDrag` ~L482–486), so the run scales as one rigid unit; no tilt
    on runs (a tilted long Spider run swings its bottom ~20 px).
  - **Every card in `activeDragStack`** moves its own shadow to the lifted offset.
  - Lift-in is a short custom UniTask tween (~80 ms, no DOTween in project). **Lift-out is
    immediate** and happens *before* any reparent/restore: `SetParent(…, true)` keeps world
    scale, so a still-scaled card would bake the lift into its new parent. Call sites:
    `OnEndDrag` (resolved and unresolved) and `AbortLingeringDrag`.
  - Drag position save/restore uses parent + `anchoredPosition` only, so root scale/rotation
    don't interfere. A card must never stay lifted. All values `[SerializeField]`.

### Assets
- `Assets/Sprites/Table/felt_green.png` — gradient + vignette + faint noise, baked at half
  reference (≈540×960), bilinear; compression chosen so the gradient doesn't band (check on
  device). Colors from mockup C: center `#2f7466`, mid `#22574d`, edge `#173d36`, ellipse centered
  slightly above middle.
- `Assets/Shaders/UI/TableFelt.shader` — UI-Default-compatible (stencil, `_ClipRect`,
  `UNITY_UI_ALPHACLIP`), properties: center/mid/edge colors, center position, radius, vignette
  strength, noise strength/scale. Procedural noise (hash), no texture. Material
  `TableFelt_Green.mat` tuned to match the PNG.
- Theme assets `Table_FeltGreen.asset` (PNG) and `Table_FeltGreenShader.asset` (**null sprite** +
  material — see final values); `TableThemeCatalog.asset` with both entries + thumbnails (thumbnails stay local,
  like skins).
- `Assets/Sprites/UI/card_shadow.png` — blurred rounded rect, 9-slice borders, in the UI atlas.
- Empty slot sprite: translucent rounded slot (white ~22% stroke, black ~10% fill) replacing
  `highlight.png` *on the placeholder only* if `highlight.png` is shared elsewhere.

### Addressables
- New groups `Tables-Local` (PNG theme) and `Tables-Remote` (shader theme + material + shader),
  configured like `Skins-Local` / `Skins-Remote` (same profile load paths).
- Remote build lands in `ServerData/<platform>/`; the shader must be in the remote bundle (or a
  dependency bundle) — verify no pink table in a player build loading from the remote path.

## Verification

- EditMode tests mirroring `SkinServiceTests` for `TableThemeService` (default, restore saved,
  unknown saved → default, select persists, select same is no-op, release-old-after-load), plus:
  saved theme load throws at init → default applied **and preference unchanged**; select
  throws → current theme and preference unchanged.
- `uloop compile` clean; EditMode suite green.
- Play-mode check in editor: every game type shows the PNG theme, shadows, slot style; drag lift
  on single card and on a stack; drop, invalid drop (shake), and lost-`OnEndDrag` all settle.
- Switch theme in Settings mid-game → background swaps live, persists across restart.
- Remote: Addressables build, load shader theme from `ServerData` in a player/"Use Existing
  Build" mode — no pink, no missing material. Then select it, go offline (or point the remote
  path at nothing), cold-start: default PNG theme shows, startup isn't blocked, and going back
  online restores the shader theme.
- Before/after screenshot of Klondike at 1080×1920 for the user.

## Left to the builder

- Exact shadow sprite size/blur, offsets, and lift tween duration (start: rest offset 0,-3 px /
  lifted 0,-10 px, ~80 ms) — tune by eye against the mockup.
- Whether to share the tile/select view between skins and tables via a tiny display record, or
  keep a separate `TableThemeTileView` — choose the smaller diff that doesn't change skin UI
  behavior.
- Whether the theme gateway reuses a generic Addressables load/release helper extracted from
  `AddressableSkinAssetGateway` — only if mechanical and skin tests stay green.
- How the PNG is produced (one-off editor script or external tool); commit the generator only if
  it's small.

## Final implemented values (2026-11-19)

Tuned by eye against the mockup; these supersede the "start:" numbers above.

- **Shader felt (`TableFelt_Green.mat`)**: radial center `(0.5, 0.62)`, radius `(0.85, 0.65)`.
- **Card shadow**: 9-sliced `card_shadow.png`, rect `±16`, rest offset `(0, -6)`, alpha `0.5`.
- **Lift**: scale `1.05`; tilt `-2°` for a **single-card** drag only (runs do not tilt); lift-in
  `80 ms`, lift-out immediate (before any reparent/restore); shadow offset `(0, -6)` → `(0, -14)`.
- **Shader theme uses a null sprite.** The `Image` sprite normally supplies atlas UVs; with a
  packed white sprite the shader's procedural gradient would be computed over the atlas
  sub-rectangle UVs instead of the full rect. A null sprite gives the Image full 0–1 UVs, so the
  gradient and vignette span the whole table. `TableBackgroundView` therefore applies
  `sprite = null` + material for this theme.

### Verification outcome (Windows editor, Use Existing Build, 2026-11-19)

- New Build: `ServerData/StandaloneWindows64/tables-remote_assets_table/felt-green-shader_<hash>.bundle`
  (~20 KB). Build layout: `TableFelt.shader` and `TableFelt_Green.mat` are inside that bundle; no
  duplicated assets; only dependency is the built-in monoscripts bundle.
- The "remote" was a local `python -m http.server` stand-in at `127.0.0.1:8765` serving
  `ServerData/`; nothing was uploaded, so the real CDN (R2) path is **unverified**.
- `felt-green-shader` loaded from that stand-in (catalog hash + bundle fetched over HTTP), no
  pink, no errors or warnings.
- Offline cold start with the saved preference `felt-green-shader`: PNG felt shown, one failed
  remote load (Addressables error chain) + one `[TableThemeService] … failed to load` warning,
  preference kept; reachable again → shader theme restored.
- Bundle layout confirmed for **StandaloneWindows64 only**. Android / WebGL player builds: **not
  verified** (no build available in this pass) — a player check on both gates the release tag.
