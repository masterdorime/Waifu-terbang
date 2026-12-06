# HANDOFF — Sora Circuit GP UI/UX

**Written:** 2026-12-03
**Branch:** `ui/menu-shell`
**Worktree:** `C:\Users\TRISTAN\.local\share\opencode\worktree\efae76\ui-menu-shell`
**Unity:** 6000.3.29f1 (6.3 LTS) — do not change
**Latest commit at handoff:** `70095f0`; the P0 promotion commit follows the handoff doc.
**P0 status:** done — `MainMenu.unity` is the Canyon Heat scene (see §3, §9).

Read this before touching anything. Then read:

1. `docs/NEXT_AGENT_TASK.md` — **the current task queue** (main-menu reference match,
   catwalk/lean pose, background polish, remaining screens, commands, asset licences).
2. `docs/UI_AGENT_BRIEF.md` — ownership, forbidden files, non-negotiables.
3. `docs/UI_DIRECTION.md` — the current art direction: PSX world, high-fidelity editorial UI.
4. `docs/ASSET_CANDIDATES.md` — imported assets, licences, fallbacks.
5. `docs/mocks/README.md` — the HTML concept, the 3D blockout, captures.
6. `CREDITS.md` — fonts, 3D model, Poly Haven texture and placeholder licences.

---

## 0.0 Latest — enclosed hangar backdrop (2026-12-06)

The owner called the low-poly canyon visible through the hangar bay ugly. The Main Menu
now closes the bay with a **concrete/steel hangar back wall and recessed bay door** instead
of the mountain, using a CC0 Poly Haven `Concrete Wall 008` diffuse texture
(`Game/Assets/_Project/UI/Art/Textures/HangarConcrete008.jpg`).

- Applied with `Sora/UI/Tune Main Menu Background`; this edits the saved `MainMenu.unity`
  instead of rebuilding the whole scene (the full `BuildMainMenu` has hit host OOM).
- The new wall/door is built in `CanyonHeatSceneBuilder.ApplyHangarBackdrop`, with ribs,
  door slats, a door strip light, wall practicals, wall wash spots and a floor glow.
- `MenuPost.asset` now has a **Gaussian Depth of Field** (`start 22`, `end 60`,
  `maxRadius 2.0`) so only the far wall softens; Akari and the jet stay sharp.
- Current captures: `docs/mocks/mainmenu-1080.png` / `-720.png`.
- Verification after the pass: EditMode **28/28**, `VerifyMainMenu` passed,
  `MenuSmokeTest.EditModeBuild` passed.
- Remaining background issues: the bay door still reads dark, a soft blue specular orb
  appears on the right tevy wall, and the jet's sun shadow makes a hard diagonal wedge on
  the floor. These are listed in `docs/NEXT_AGENT_TASK.md`.
- The owner's reference is now committed at `docs/reference/main-menu-owner.png`; it is
  the authority for the rail lean, scale and composition, not shipped art.

## 0.0.1 Main Menu reference pass (2026-12-06)

- Added `Menu Catwalk`: deck, posts, top/mid rails, kick plate, hazard base, rail glint and
  a thin top-rail highlight, built in `CanyonHeatSceneBuilder.ApplyMenuCatwalk`.
- Akari is now **4.2 m** (about 75% of the 1080 frame), settled into the pose, with her
  right hand solved out onto the top rail and her feet crossed in X/Z. `MenuPilotIdle`
  owns a two-bone IK solver and a world-space torso lean; breath, hair and blink still
  run; `ApplyForCapture` still poses the edit-mode capture.
- Fixed the blue orb by deleting stale generated wall lights and naming regenerated
  wall/catwalk spots so they do not accumulate on repeated tunes.
- The 1080/720 captures are updated in `docs/mocks/`.
- Remaining Main Menu polish: bay door still dark; residual floor shadow band; red pylon
  artifact under the MiG (asset issue); MiG-35 vs `KESTREL-07` naming.
- Verification: `VerifyMainMenu` passed and `MenuSmokeTest.EditModeBuild` passed on the
  committed scene. The EditMode test runner exited without a result XML on the unstable
  host retry; the last completed run was 28/28. Rerun the command in
  `docs/NEXT_AGENT_TASK.md` when convenient.
- Remaining screens: Friend Lobby, Garage/Aircraft Select.

## 0.0.4 Settings screen wired (2026-12-06)

- Added `SettingsScreen` / `Settings.unity` in the existing `MenuScreen` grammar:
  five tabs, focusable value rows with `< >` cycling, PlayerPrefs persistence, Apply and
  Back. It does not modify ProjectSettings at runtime.
- Added `MenuNav.Settings`, `MenuSession.ReturnScene`, and `Settings.unity` to Build
  Settings (after Results). Main Menu SETTINGS now routes to it instead of a toast.
- `MenuSmokeTest` now includes Settings; EditMode smoke passes.
- Capture: `docs/mocks/settings-1080.png` / `-720.png`.
- Friend Lobby remains deferred and still shows its not-wired toast.

## 0.0.3 Cinematic rendering pass (2026-12-06)

- Rebuilt the Main Menu light rig around a local `MenuAtmospherePreset` asset:
  neutral character key, cool fill/rim, warm practicals with cookies, floor/platform bounce,
  tuned SSAO, light probes and reflection probe.
- Added CC0 PBR maps for concrete floor, concrete wall and metal; PBR floor/wall/steel
  materials; platform seams, guide dashes, tire marks, bay stencil and a maintenance cart.
- Added a depth-aware `Sora/VolumetricBeam` shader, beam noise/dust and exponential fog for
  visible god rays. It is a beam approximation, not URP froxel volumetric fog.
- Raised URP quality to Forward+, MSAA 4, 2K shadows, 4 cascades, tighter shadow bias;
  SSAO tuned through `PC_Renderer.asset`.
- Composition: Akari shifted right; rail moved behind her and shortened so it no longer
  crosses the aircraft; the box platform was replaced with a lit tiled plane.
- Full notes and URP limitations: `docs/CINEMATIC_PASS.md`.
- Captures: `docs/mocks/mainmenu-1080.png` / `-720.png`; comparison in
  `docs/mocks/cinematic/`.
- Remaining polish: no true APV/baked GI or froxel volumetric; bay-door darkness and the
  MiG pylon artifact remain. Remaining screens: Settings, Friend Lobby, Garage/Aircraft.

## 0.0.2 Owner railing + standing platform (2026-12-06)

- The procedural catwalk was replaced with the owner-supplied **`railing.glb`**
  (`UI/Models/Railing/Railing.glb`, 236 renderers). Project steel materials replace the
  imported materials; the model sits at the standing-platform edge. The GLB is a thin
  wireframe handrail with one end panel, so the builder adds structural top/mid rails and
  posts around it; otherwise it reads as a single black line at menu distance.
- Added a **standing platform** under Akari (`Pilot Platform`) with edge trim, plate seams
  and a hazard strip.
- The owner explicitly did not want a rail lean. Akari uses the existing
  **`FemaleStandingPose`** with `MenuPilotIdle.ConfigureStandingFeet` planting her feet on
  the platform; the rail-lean IK is off.
- The rail model is credited as user-supplied in `CREDITS.md`; licence/author still needs
  confirmation before release.
- Captures: `docs/mocks/mainmenu-1080.png` / `-720.png`.
- Remaining screens: Settings, Friend Lobby, Garage/Aircraft Select.

---

## 0. Latest — 3D Akari portrait (2026-12-05)

The Pilot Overview hero is now a rigged 3D anime girl, not the 2D standee.

- **Model:** "Rigged Kawaii Anime Girl Casual Style 3D Model" by **KaosVS** on CGTrader,
  CGTrader Royalty Free License (no AI). Supplied as an FBX with 148-bone Rigify-style
  rig, 12 blend shapes (`Blink L`, `Blinl R`, etc.) and no animation clips.
  Files: `Game/Assets/_Project/UI/Models/AnimeGirl/`.
- **Look:** the hair is recoloured to Akari lavender/silver (`HairAkari.png`); the outfit
  is tinted to the Sora palette (`ClothesAkari.png`, black shorts, red bag/strap).
  Materials: `PilotBody`, `PilotHair`, `PilotClothes`, `PilotShirt`, `PilotShorts`,
  `PilotShoes`, `PilotBag`.
- **Presentation:** `PilotStageController` sets up a dedicated layer-8 stage camera,
  render texture, three-point lights and an arms-down / breathing / hair-sway pose.
  `MenuSceneBuilder.BuildPilotPortrait` bakes 6 idle cells + 2 blink cells at 696×1320
  into `Game/Assets/_Project/UI/Resources/PilotPortrait.png` (4×2 sheet). The screen
  cycles the sheet and applies the blink at intervals.
- **Why baked rather than live:** the uGUI render-texture path lifted the portrait's
  colours (sRGB/UI pipeline mismatch) and a runtime readback/Texture2D path did not
  survive a graphics build reliably. The baked sheet keeps the exact studio render and
  costs nothing per frame. The live stage, camera and rig remain in
  `CharacterSelect.unity`, hidden; re-enable the stage when the UI/camera colour path is
  solved.
- **Bake command:** run `MenuSceneBuilder.BuildCharacterSelectOnly` **without**
  `-nographics` so the portrait can render. With `-nographics` the builder skips the
  bake and keeps the committed `PilotPortrait.png`. `Sora/Build/Rebuild Pilot Portrait`
  re-bakes only the sheet from the saved scene.
- **Verification:** compile check passed; the 1080/720 captures are in
  `docs/mocks/character-select-*.png`. The EditMode smoke/test runs were attempted after
  the bake but the host ran out of memory (orphan Unity processes were cleared
  afterwards); the pre-model EditMode suite was 28/28. Re-run on a machine with headroom.
- **Pilot Overview UI pass 2026-12-05:** the showcase sits directly on the paper page
  with a transparent re-baked portrait sheet — no studio panel, grey card, vignette or
  floor band. A single full-width dark-grey floor line runs along the bottom edge, just
  above the control bar and below the cropped figure. The red vertical and red floor line
  are removed. The figure uses a head-to-knee editorial crop (~1.25×), is lowered for
  deliberate headroom below the top bar, and has its lower legs cut like the reference.
  FLOW is now `FLOW LEVEL / 05 / 05`; redundant flow pips, callsign duplicate,
  name pips and giant ghost number were removed. Mechanics moved up; attributes are now
  four horizontal rows below them (9.5px labels, 22px right-aligned values, 300px bars,
  50% baseline notch). Records sit below the stats. Loadout cards gained equipment codes
  and an ACTIVE livery state. The right yellow edge was reduced to a slim strip; the
  paper circle is softened; the roster has a top selection underline.
- **Main Menu 3D pilot 2026-12-05:** Akari's rigged FBX now stands centre-left in the
  hangar (`Tune Main Menu Pilot` / `BuildInto`). Canti is no longer instantiated. The
  pairing is pinned to AKARI/KESTREL-07. A dedicated warm key, cool fill, cool rim and
  floor pool light her; the existing URP Lit materials and MenuPost grade do the rest.
  `MenuPilotIdle` drives arms-down, breathing, hair and blink; `ApplyForCapture` poses her
  for the edit-mode capture. The Akari FBX is imported Humanoid and the supplied Mixamo
  **Female Standing Pose** is retargeted via `MenuPilotPose.controller` (clip
  `mixamo.com`, single-frame pose). `MenuPilotIdle` is pose-driven: the Animator owns the
  body, while the script layers only small breath, hair and blink offsets. The supplied
  clip reads as a walking/standing stance; for the reference rail lean, supply a leaning
  idle clip. Captures: `docs/mocks/mainmenu-1080.png` / `-720.png`.
- **Remaining screens:** Settings, Friend Lobby, Garage/Aircraft Select.

---

## 1. The one-paragraph state

The menu shell exists as code-driven uGUI. The current visual target is
`CanyonHeatBlockout.unity`: tevy hangar geometry, MiG-35, Akari as the 3D pilot, a low-poly
mountain, a Poly Haven HDRI sky, and the Canyon Heat sidebar (`CanyonHeatScreen.cs`).
It is a **vertical slice / blockout**, not a final look. `MainMenu.unity` now uses the
Canyon Heat scene; `CharacterSelect` / `Garage` / `Results` still use the older
`CharacterSelectScreen` / `GarageScreen` / `ResultsScreen` layouts. The eight new
reference screens supplied by the owner on
2026-12-03 are the target for the full UI: Game Mode Selection, Garage/Aircraft Select,
Character Select, Friend Lobby, In-Game HUD, Pause Menu, Race Results, Settings.

Do not re-derive the style. Continue it.

---

## 2. Ownership / guardrails

The brief owns only:

```
Game/Assets/_Project/Scripts/UI/**
Game/Assets/_Project/UI/**
Game/Assets/_Project/Scenes/MainMenu.unity
Game/Assets/_Project/Scenes/CharacterSelect.unity
Game/Assets/_Project/Scenes/Garage.unity
Game/Assets/_Project/Scenes/Results.unity
Game/Assets/_Project/Tests/EditMode/UI/**
```

Never edit (read only or coordinate first):

```
Game/Assets/_Project/Scripts/Sim/**
Game/Assets/_Project/Scripts/View/**
Game/Assets/_Project/Scripts/Track/**
Game/Assets/_Project/Scenes/FlightTest.unity
Game/Assets/_Project/Scenes/HairpinTest.unity
Game/Assets/Editor/FlightSceneBuilder.cs
Game/Assets/_Project/Tests/EditMode/FlightSimTests.cs
Game/Packages/manifest.json
Game/ProjectSettings/**
Game/Assets/Settings/**
Game/Assets/ThirdParty/VNTG/**
Game/Assets/_Project/Art/Palette/**
```

Shared files already changed by this branch:

- `Game/Packages/manifest.json` + `packages-lock.json` — added `com.unity.cloud.gltfast 6.21.0`.
- `Game/ProjectSettings/EditorBuildSettings.asset` — menu scenes added.
- `Game/Assets/TextMesh Pro/**` — TMP Essential Resources imported.

If you add more scenes, update `EditorBuildSettings` with owner awareness. The gameplay
owner also touches `FlightTest.unity` and the build settings.

`.playwright-mcp/` and `Game/Game.slnx` show up as local noise; do not commit them.

---

## 3. Current scenes

| Scene | Screen script | Status |
|---|---|---|
| `MainMenu.unity` | `CanyonHeatScreen` | **Live main menu** - Canyon Heat showroom, promoted 2026-12-03; Akari 3D hangar character and character light rig added 2026-12-05. |
| `GameModeSelect.unity` | `GameModeScreen` | **Built 2026-12-04** — four photographic mode cards, gold selected state, owner art. In build settings after MainMenu. |
| `PauseMenu.unity` | `PauseScreen` | **Built 2026-12-04** — huge PAUSED, vertical action list, gameplay-time pause, multiplayer key art. Integration into FlightTest is still gameplay-owner work. |
| `CharacterSelect.unity` | `CharacterSelectScreen` | **Pilot Overview 2026-12-05** - light paper dossier, four-pilot strip, dark Akari 3D portrait sheet, flight stats/mechanics, flow/loadout. Enter selects and goes to Garage. |
| `Garage.unity` | `GarageScreen` | Older layout. Needs the new reference pass. |
| `Results.unity` | `ResultsScreen` | **Built 2026-12-04** — 1ST/time/stats, Akari portrait, classification panel, REMATCH/MAIN MENU. Placeholder race data. |
| `CanyonHeatBlockout.unity` | `CanyonHeatScreen` | Dev blockout of the same build. Not in build settings. |

`FlightTest.unity` and `HairpinTest.unity` are gameplay scenes; do not edit them. They
currently use `DebugHud` (IMGUI) from `Scripts/UI/DebugHud.cs`. Replacing that with a real
uGUI HUD needs gameplay-owner coordination because the scene attaches it.

---

## 4. Current code map

Core shell (uGUI):

- `MenuTheme.cs` — palette, type sizes, margins, transition constants.
- `MenuFonts.cs` — HarmonyOS Sans + Iosevka TMP assets (Resources/MenuFonts).
- `MenuInput.cs` — keyboard + gamepad polling, repeat, optional mouse.
- `MenuButton.cs` — focus visuals, marker, underline.
- `MenuFocusGroup.cs` — single focus index.
- `UiFactory.cs` — canvas/rect/image/text/rule/dither/gradient helpers.
- `MenuScreen.cs` — fade, toast, navigation, hover/click.
- `MenuNav.cs` — scene name constants.
- `MenuSession.cs` — selected pilot, roster, PlayerPrefs.
- `RosterDefinition.cs` — pilot/aircraft data + `RosterFactory.CreateDefault()`.
- `MenuButtonFactory.cs` — primary/route button recipes.

Current target screen:

- `CanyonHeatScreen.cs` — condensed-italic SORA mark, pairing nameplate/stats/flow,
  large RACE action in the bottom-left, quiet route index, bordered player/season cards,
  transparent footer, keycaps, viewport frame. **The heat ladder was removed from the
  main menu** — it is a season/leaderboard idea, not a main-menu navigation.
- `MenuPilotIdle.cs` - live 3D Akari idle for the Main Menu: arms-down pose, breathing,
  hair sway, blink shape weights and eye squash. `ApplyForCapture` poses her for edit-mode
  captures. The hangar version uses the opposite world-forward arm sign because she faces
  the camera at yaw 180.
- `CanyonHeatSceneBuilder.cs` - one build body (`BuildInto`) used for both
  `CanyonHeatBlockout.unity` and `MainMenu.unity`; imports GLBs, builds the dusk sky
  plate, the supplied mountain canyon wall, set dressing, warm bay/rim lights, lamp
  glows, light shafts, dust, floor, one-shot reflection probe and the post volume.
  `VerifyMainMenu` asserts the scene; `CaptureMainMenu` composites the graded scene with
  a post-free UI pass.
- `GameModeScreen.cs` — four photographic mode cards (Time Trial, Ghost Race, Friend
  Lobby, Multiplayer), gold focus frame, `Esc BACK` / `Enter CONFIRM`. Time Trial and Ghost
  route to Character Select; lobby/multiplayer toast until those screens exist.
- `PauseScreen.cs` — huge PAUSED, RESUME/RESTART/CONTROLS/SETTINGS/RETURN TO LOBBY/MAIN
  MENU. Stops gameplay time while open and restores it on resume/back. Loads the
  multiplayer key art as its backdrop. Loading it additively over FlightTest is the
  remaining gameplay-owner integration.
- `ResultsScreen.cs` — 1ST/time/NEW RECORD, BEST LAP/AVG SPEED/DRIFT TIME, Akari portrait,
  four-place classification panel, REMATCH/MAIN MENU. Values are placeholder race data;
  wire to a real result payload when the sim exposes one.
- `CharacterSelectScreen.cs` — reference-style Pilot Overview: light paper page, top
  four-pilot strip, dark Akari 3D portrait panel, left flight dossier (SPEED/HANDLING/
  DRIFT/BOOST, best lap/wins/peak flow, keybound mechanics), right FLOW `05`, a narrow
  yellow edge stripe and light aircraft-loadout cards. Focus previews; Enter commits
  `MenuSession.SelectedIndex` and goes to Garage. Roster is AKARI / REN / MIRA / GHOST.
  Akari's hero is the baked 4×2 `PilotPortrait.png` sheet (6 idle cells + 2 blink cells)
  animated by `_portraitFrame`; the other pilots keep the 2D crops.
- `PilotStageController.cs` — rig-animation harness for the 3D Akari model. Caches the
  arms-down pose, breathing/head/hair sway, blink shapes/eye squash, camera drift and the
  render-texture stage. `BakeFrame` writes a 696×1320 cell into the portrait sheet at
  build time. The live stage is built in `CharacterSelect.unity` but hidden; the screen
  uses the baked sheet.
- `RosterFactory` now has four pilots: AKARI / SUNLINE / KESTREL-07, REN, MIRA and GHOST.
  This changes the main-menu pairing from CANTI/MIG-35 to AKARI/KESTREL-07.
- `MenuProbeRefresh.cs` — renders the realtime reflection probe once on enable.
- `UI/Shaders/BlitAlpha.shader` — capture-time UI composite.
- `UI/Shaders/UnlitGradient.shader` — unfogged sky/canyon plate.
- `MenuFonts.cs` — adds the Condensed Black/Bold/Medium Italic SDFs.
- `MenuTheme.cs` — adds UI-only signal red `R1 #D1394F` and deep red `R2 #8E2231`.
- `GltfImportSmoke.cs` — verifies GLB imports.
- `CanyonMaterialInspect.cs` — logs material/shader/texture assignments.
- `MenuSceneBuilder.cs` — builds Game Mode Select / Character Select / Garage / Results
  and the roster asset. `BuildMainMenu` delegates to `CanyonHeatSceneBuilder` so `BuildAll`
  cannot regress the promoted menu. `BuildGameModeSelectOnly` rebuilds just the new scene.
  `BuildPilotStage` / `BuildPilotPortrait` create the hidden 3D stage and bake the portrait
  sheet; the bake is skipped under `-nographics`. `Sora/Build/Rebuild Pilot Portrait`
  re-bakes from the saved scene.
- `MenuCapture.cs` / `MenuSmokeTest.cs` — old-scene capture and smoke tests.

---

## 5. Art direction / rules already decided

**World vs UI**

- Gameplay environment: PSX low-poly, 32-colour world palette, dither.
- Menus/UI: high-fidelity editorial; not PSX-constrained.
- Menu hero: high-fidelity showroom, not a greybox primitive.

**Palette (UI)**

- Ink `#121316`, charcoal `#23262B`, steel `#3E4348`, grey `#6B7075`,
  pale `#A9ADA8`, paper `#F2EEE8`.
- Signal yellow `#F0C838`: action/focus/“act now”.
- Racing red `#A85060`: identity/rival/danger/section rules.
- Signal red `#D1394F` + deep red `#8E2231`: UI-only editorial tokens measured from the
  owner reference (logo plate, hot-lane arrow, FL5, section accents).
- Tier/flow: cyan `#40D8E0`, yellow `#F0C838`, red `#D1394F` (FL3/FL4/FL5).
- No new hues without recording them as UI tokens.
- Yellow is a verb. Red is not the focus state.

**Type**

- **HarmonyOS Sans** — headings, body, UI. Free commercial/embedding under the HarmonyOS
  Sans Fonts License; credit required, no modification.
- **HarmonyOS Sans Condensed Italic** — the editorial display/label voice (SORA, RACE,
  names, tracked labels). Same family and licence; Medium/Bold/Black are in the project.
- **Iosevka** — numbers, telemetry, IDs, key caps. SIL OFL 1.1.
- **Novecento Sans Wide** — not used. Free styles are desktop-only; app embedding needs
  a paid licence. Do not embed the free files.
- **Barlow / Barlow Condensed** — removed from the project. Do not reintroduce.
- **SF Mono / SF Compact** — Apple-proprietary; do not use.

**Layout / materials**

- One hero action, one quiet index. Large quiet dark fields.
- Flat editorial panels, 1px rules, cut/angled corners, contour/halftone/dither motifs.
- No rounded glass cards, no bloom on the PSX world. The menu-showroom camera may use a
  restrained grade (ACES, vignette, grain, ≤0.12 bloom); the UI stays out of the grade.
- Motion 80–120 ms, ease-out, no bounce.
- Keyboard + gamepad only; mouse optional, never required.
- Cache strings; no per-frame string allocation in HUD/menu code.

**What was rejected**

- Thermal/false-colour treatment. The owner explicitly said no thermal.
- Endfield official images/assets. Principles only.
- 2D-only mock as the final shipping architecture. It is a reference/prototype shortcut.

---

## 6. Assets in the project

### Current scene

| Asset | Path | Licence | Status |
|---|---|---|---|
| tevy hangar geometry | `Game/Assets/_Project/UI/Models/TevyHangarFlat.glb` | CC0 | Imported. KTX2/meshopt textures stripped; flat palette materials. |
| MiG-35 | `Game/Assets/_Project/UI/Models/MiG35.glb` | User-supplied; confirm | Imported. Needs pitch −90° (handled in builder) to lie horizontal. |
| Canti | `Game/Assets/_Project/UI/Models/Canti/scene.gltf` | CC-BY-4.0 | Imported but no longer used in the Main Menu. Credit in `CREDITS.md`. |
| Low-poly mountain | `Game/Assets/_Project/UI/Models/MountainLowPoly.glb` | **CC-BY-4.0** (adventurer, Sketchfab) | Retained but **not used in the hero**: it is a detailed rock patch that reads as a wall at menu scale. Credit is in `CREDITS.md`. |
| Goegap HDRI | `Game/Assets/_Project/UI/Art/Sky/goegap_4k.hdr` | CC0 | Retained as a fallback; the current menu uses `UI/Art/Sky/DuskGradient.asset` + `MenuDuskSky.mat`. |
| Innerscene F-15 / hangar | `UI/Models/F15Eagle.glb`, `AircraftHangar.glb` | CC0 | Imported fallbacks; not in the current scene. |
| Akari standee | `UI/Art/AkariStandee.png`; cropped `UI/Resources/AkariPortrait.png` | Owner-supplied reference | Used as the Results portrait and the Pilot Overview 2D fallback. Confirm authorship/rights before release. |
| Akari 3D model | `UI/Models/AnimeGirl/AnimeGirlKawaii.fbx` + `Textures/` | CGTrader Royalty Free (no AI), KaosVS | Rigged FBX, now imported as Unity Humanoid, 148 bones, blend shapes; used for the baked Pilot Overview portrait and the Main Menu hangar character. Recoloured textures `HairAkari.png`, `ClothesAkari.png`; materials in `Models/AnimeGirl/Materials`. Credit in `CREDITS.md`. |
| Akari standing pose | `UI/Models/AnimeGirl/Animations/FemaleStandingPose.fbx` + `MenuPilotPose.controller` | Mixamo / Adobe terms | Animation-only Mixamo pose retargeted to Akari's Humanoid avatar; assigned to the Main Menu Animator. Credit in `CREDITS.md`. |
| Akari portrait sheet | `UI/Resources/PilotPortrait.png` | Original render derivative | 4×2 sheet, 696×1320 cells: 6 idle + 2 blink. Baked from the rigged model. |
| SORA logo | `UI/Resources/SoraLogoLight.png` | Owner-supplied | Used as the top-left wordmark; dark wordmark recolored to paper white for the dark UI. |
| Canyon key art | `UI/Resources/CanyonPreview.jpg` | Owner-supplied | Used as the bottom-right season-card preview. |

### Fonts

```
Game/Assets/_Project/UI/Fonts/HarmonyOS_Sans_Regular.ttf
Game/Assets/_Project/UI/Fonts/HarmonyOS_Sans_Medium.ttf
Game/Assets/_Project/UI/Fonts/HarmonyOS_Sans_Bold.ttf
Game/Assets/_Project/UI/Fonts/HarmonyOS_Sans_Black.ttf
Game/Assets/_Project/UI/Fonts/HarmonyOS_Sans_Condensed_Medium_Italic.ttf
Game/Assets/_Project/UI/Fonts/HarmonyOS_Sans_Condensed_Bold_Italic.ttf
Game/Assets/_Project/UI/Fonts/HarmonyOS_Sans_Condensed_Black_Italic.ttf
Game/Assets/_Project/UI/Fonts/Iosevka-Regular-Subset.ttf
Game/Assets/_Project/UI/Fonts/LICENSE-HarmonyOS-Sans.txt
Game/Assets/_Project/UI/Fonts/LICENSE-Iosevka.md
```

### Known import issues

- tevy GLB uses `EXT_meshopt_compression` + `KHR_texture_basisu`. glTFast 6.21 fails on
  the KTX2 textures. The current `TevyHangarFlat.glb` was produced by:
  `gltf-transform copy` → `dequantize` → strip textures/materials to flat colours.
  To get the real tevy PBR look, install KTX-Software (`ktx.exe`) and run
  `gltf-transform ktxdecompress`, then `dequantize`, then import.
- The MiG GLB needs pitch −90° to sit correctly; the builder handles that with `FitTo`.
  The Akari FBX is already Unity Y-up and is fitted with pitch 0.
- Canti is a low-poly robot placeholder; it remains in the project but the Main Menu now
  uses Akari's rigged FBX instead.

---

## 7. Current visual status / known problems

- `MainMenu` now uses the condensed-italic type, the hot red token, the gradient rail,
  the dark selected row with a red rule/arrow, and the transparent footer.
- The dusk pass added a warm procedural sky plate, the supplied **mountain canyon wall**
  (CC-BY-4.0, tinted via a material property block and layered three deep), warm bay/rim
  lights, lamp glows, light shafts, dust, a post-processing volume (ACES, vignette, grain,
  low bloom) and a one-shot reflection probe. The composite capture keeps the UI out of
  the grade.
- The mountain is back in the hero as the canyon wall. Its left edge is tucked behind the
  rail and its top behind the hangar frame; the fog softens the rock texture. The model's
  red pylon/centreline artefact under the MiG is a MiG-35 asset issue, not set dressing.
- The floor is dark/matte; a previous glossy puddle blew out (removed). If a wet floor is
  wanted, use a masked planar reflection, not a single glossy plane.
- Tevy materials are flat because textures were stripped. The hangar reads as clean grey
  structure rather than a detailed PBR hangar.
- Lamp glows, light shafts and dust are in; workers/crates are still nearly invisible at
  the current exposure. The season thumbnail is still a block, and the reference’s
  bottom-right season banner is missing.
- UI is uGUI. Chamfered corners, stripes, borders and keycaps are now present, but exact
  reference spacing, photo thumbnails and the full 8-screen set are still open.
- At 1280×720 the UI fits; verify the enlarged nav/labels.
- The old `MainMenuScreen` code is still in the repo but no longer attached to any scene.
- No Game Mode, Friend Lobby, Pause, or Settings scenes.
- No real in-game HUD; `DebugHud` is the IMGUI placeholder in gameplay scenes.

---

## 8. The new owner references (2026-12-03)

These eight images are the new authority for the full UI. They are more conventional
“game UI” than the earlier Endfield-style sidebar: dark charcoal background, one yellow
selected/action state, red slash accent, white text, small caps, thin rules, angled/cut
cards, and photographic hangar/canyon backdrops. Keep HarmonyOS Sans + Iosevka and the
charcoal/yellow/red system, but adopt this screen grammar.

### 8.1 Game Mode Selection — BUILT 2026-12-04

Implemented as `GameModeSelect.unity` / `GameModeScreen.cs`. Owner-supplied card art:
canyon key art (Time Trial), Gemini ghost jet, Gemini pilots, Gemini canyon duel, and the
hangar background. Time Trial/Ghost route to Character Select; Lobby/Multiplayer toast.

- Top-left red slash + `Game Mode Selection`.
- Heading `SELECT MODE`.
- Four large cards:
  1. **TIME TRIAL** — selected, gold border, canyon road image, subtitle
     “Beat your record.”
  2. **GHOST RACE** — hangar image, “Race against your best run.”
  3. **FRIEND LOBBY** — canyon image, “Create a room.”
  4. **MULTIPLAYER** — hangar image, “Compete online.”
- Footer: `Esc BACK`, `Enter CONFIRM`.

### 8.2 Garage / Aircraft Select

- Header `Garage / Aircraft Select`.
- Left edge: vertical aircraft thumbnail strip (4 thumbnails).
- Hero: large aircraft in a dark hangar, three-quarter, lit.
- Right: Akari portrait, cropped at the right edge.
- Nameplate: `KESTREL-07 /// INTERCEPTOR`.
- Stats: SPEED / HANDLING / DRIFT bars.
- Livery swatches along the bottom.
- Footer: `Esc BACK`, `SELECT`.

### 8.3 Character Select — BUILT 2026-12-04

Implemented as a reference-style **Pilot Overview** on a light paper dossier:
four-pilot strip, dark Akari portrait panel, left flight dossier (SPEED/HANDLING/DRIFT/
BOOST, best lap/wins/peak flow, four keybound mechanics), right FLOW `05`, a narrow yellow
edge stripe and light aircraft-loadout cards. Focus previews the pilot; Enter commits and
goes to Garage. Akari uses
the standee; Ren/Mira use the lobby key-art face crops; Ghost uses the ghost-jet card.

- Header `Character Select`.
- Large Akari portrait left/center, cropped; nameplate `AKARI` and red `// SUNLINE`.
- Bio: “A calm pilot, always one step ahead.”
- Stats: SPEED / HANDLING / DRIFT.
- Right: four portrait cards; selected card gold border.
- Footer: `Esc BACK`, `Enter SELECT`.

### 8.4 Friend Lobby

- Header `Friend Lobby`.
- `Room: Sky Riders` + `PRIVATE` chip; `Room Code: 4827-19`.
- Player list: You/AKARI Ready, Rin/Rin Ready, Aira/Mira Not Ready, Ghost/Ghost Not Ready.
- Course card: `CANYON CIRCUIT`, `3 LAPS`, canyon image.
- Footer: `Esc BACK`, `Invite`, `START RACE`.

### 8.5 In-Game HUD

- Top-left `POSITION 1/4`.
- Top-right `LAP 2/3`, time `01:24.82`.
- Right-middle minimap.
- Bottom-left `DRIFT 78%` red bar, `BOOST` bar.
- Bottom-right `384 KM/H`.
- Center: jet over the canyon.
- This is gameplay HUD; use uGUI, not UI Toolkit. Read `SimRunner`/`PlaneState`, not edit them.
  Keep per-frame allocations out.

### 8.6 Pause Menu — BUILT 2026-12-04

Implemented as `PauseMenu.unity` / `PauseScreen.cs`. Uses the multiplayer key art as the
backdrop, stops `Time.timeScale` while open, and restores it on resume/back. `RESUME` and
`RESTART` load `FlightTest`; `CONTROLS`/`SETTINGS`/`RETURN TO LOBBY` are toasts.

- Header `Pause Menu`.
- Huge `PAUSED` left; hangar/jet background.
- Vertical list: `RESUME` (gold), `RESTART`, `CONTROLS`, `SETTINGS`,
  `RETURN TO LOBBY`, `MAIN MENU`.
- Footer: `Esc BACK`, `Enter SELECT`.
- Pause should use unscaled time and not touch gameplay state without coordination.

### 8.7 Race Results — BUILT 2026-12-04

Implemented as `Results.unity` / `ResultsScreen.cs`. Uses the hangar plate, the cropped
Akari standee, placeholder race times and a four-place classification panel.

- Header `Race Results`.
- Huge yellow `1ST`; time `01:23.417` + `NEW RECORD`.
- Akari portrait center/right.
- Stats: `BEST LAP 00:40.213`, `AVG SPEED 376 KM/H`, `DRIFT TIME 24.7 s`.
- Right list: 1 Akari 01:23.417, 2 Ren +00.842, 3 Mira +02.117, 4 Ghost +05.604.
- Footer: `Esc BACK`, `REMATCH`, `MAIN MENU`.

### 8.7 Settings

- Header `Settings`.
- Left tabs: `GRAPHICS` (selected gold), `AUDIO`, `CONTROLS`, `GAMEPLAY`,
  `ACCESSIBILITY`.
- Right rows: Resolution `1920 x 1080`, Quality `High`, VSync `On`, FPS Limit `144`,
  each with `< >` arrows.
- Footer: `Esc BACK`, `APPLY`.
- Use PlayerPrefs for now; do not touch `ProjectSettings` at runtime.

---

## 9. What the next agent should do — priority order

**P0 — Promote the current target — DONE 2026-12-03**
- `MainMenu.unity` is built by `CanyonHeatSceneBuilder.BuildMainMenu()` and attaches
  `CanyonHeatScreen`; `CanyonHeatBlockout.unity` remains the dev scene.
- `MainMenu` is the first enabled scene in `EditorBuildSettings` (GUID preserved).
- `CanyonHeatScreen` still reads `MenuSession`/`RosterDefinition`.
- `VerifyMainMenu` asserts scene, component, camera, canvas and build-settings order.
- Fixed while promoting: player/season card scrims were anchored top-right while their
  copy sat bottom-right (empty black boxes); card children are now local to the card.
  Replaced the missing `❯` glyph with `»`.

**P0.5 — UI grammar + mood pass — DONE 2026-12-03**
- HarmonyOS Sans Condensed Italic (Medium/Bold/Black) added for the display voice.
- UI tokens: signal red `#D1394F`, deep red `#8E2231`.
- Rail is a gradient; RACE is a large bottom-left action with chamfered corners and hazard
  stripes; footer is transparent with keycaps. **Heat ladder removed** from the main menu.
- The top-left wordmark is the owner PNG (`SoraLogoLight.png`), recolored for the dark rail.
- The season card moved to the **bottom-right**, with the owner's canyon key art as its
  preview. The route index is spread across the bottom instead of packed at the left.
- The owner's mountain is the hero canyon wall, layered three deep with fog and a property
  block tint. Lamp glows, light shafts, dust, a dusk plate, post volume and a one-shot probe
  were added; the scene exposure was raised substantially.
- Captures composite the graded scene with a post-free UI.
- Still open: masked wet floor, worker/container visibility, season photo thumbnail,
  bottom-right season banner, MiG pylon artefact, 720p label check.
- **Opinion on the main menu:** the heat ladder was a season/leaderboard screen, not a
  main-menu control. The simpler hero + RACE + pairing + quiet index is the correct main
  menu; move the ladder to a future Season/Event screen if it is kept.

**P1 — Build the four core screens in the new reference grammar**
- Character Select — **DONE 2026-12-04** (`CharacterSelectScreen`): light Pilot Overview,
  four-pilot strip, dark Akari portrait panel, flight dossier/mechanics, FLOW/loadout.
  Focus previews; Enter selects and goes to Garage.
- Garage / Aircraft Select: aircraft hero, left thumbnail strip, pilot portrait, stats,
  livery swatches.
- Results — **DONE 2026-12-04** (`ResultsScreen`): winner block, best lap/avg speed/drift
  time, portrait, classification with gaps; placeholder data.
- Main Menu: keep the Canyon Heat sidebar as the entry, or adapt to the new header/card
  system. The owner’s latest references use a header + content card system; unify with the
  current sidebar rather than maintaining two languages.

**P2 - Add the missing screens (confirm ownership first)**
- Game Mode Selection — **DONE 2026-12-04** (`GameModeSelect.unity`, `GameModeScreen`).
- Friend Lobby.
- Pause Menu — **DONE 2026-12-04** (`PauseMenu.unity`, `PauseScreen`); in-game hook pending.
- Settings.
- These are new scenes; the original brief only owns four. Ask the owner before adding
  scenes/build settings. A single `MenuShell` scene with screen states is an alternative if
  scene merges are a concern.

**P3 — In-Game HUD**
- Build a real uGUI HUD under `Scripts/UI` (position/lap/time, minimap, speed, drift/boost).
- Read `SimRunner`/`PlaneState`; do not edit `Sim/**` or `View/**`.
- Replace `DebugHud` only with gameplay-owner coordination.

**P4 — Art pass**
- Get tevy’s real textures: install KTX-Software or convert the KTX2 textures; re-import
  the original tevy GLB with `gltf-transform ktxdecompress` + `dequantize`.
- Add planar reflection for the wet floor, light shafts, dust density, exposure/color
  grading. Fix the floor hotspot.
- Integrate Canti better or replace with the final pilot; add rim light/contact shadow.
- Add foreground gantry/truss detail and a proper season-card thumbnail.
- Confirm MiG-35 and mountain licences before shipping.

**P5 — UI polish**
- Implement angled/cut 9-slice panels, exact spacing from the references, dither/gradient
  scrims, and the header/footer system.
- Port menus to **UI Toolkit** if time allows. The HTML/CSS concept is the spec; use
  design tokens and UXML/USS. Keep the HUD uGUI.
- Verify 1920×1080 and 1280×720; no clipping, no tiny text.
- Keyboard + gamepad focus on every screen.
- Keep 28/28 FlightSim EditMode tests green.
- UI has no NUnit assembly yet (UI code lives in `Assembly-CSharp`, which a Unity test
  asmdef cannot reference). UI verification is `MenuSmokeTest.EditModeBuild` and
  `CanyonHeatSceneBuilder.VerifyMainMenu`, both headless and now exit non-zero on failure.

---

## 10. Commands

Build current Canyon Heat scene (headless):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe" `
  -batchmode -nographics `
  -projectPath "C:\Users\TRISTAN\.local\share\opencode\worktree\efae76\ui-menu-shell\Game" `
  -executeMethod Sora.UI.EditorTools.CanyonHeatSceneBuilder.Build -quit `
  -logFile "C:\Users\TRISTAN\AppData\Local\Temp\opencode\canyon-build.log"
```

Capture 1080/720 (needs graphics, no `-nographics`):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe" `
  -batchmode `
  -projectPath "C:\Users\TRISTAN\.local\share\opencode\worktree\efae76\ui-menu-shell\Game" `
  -executeMethod Sora.UI.EditorTools.CanyonHeatSceneBuilder.Capture -quit `
  -logFile "C:\Users\TRISTAN\AppData\Local\Temp\opencode\canyon-capture.log"
```

Build the live main menu (same body, saves `MainMenu.unity`):

```powershell
... -executeMethod Sora.UI.EditorTools.CanyonHeatSceneBuilder.BuildMainMenu -quit ...
```

Verify the promoted menu headlessly (exits non-zero on failure):

```powershell
... -executeMethod Sora.UI.EditorTools.CanyonHeatSceneBuilder.VerifyMainMenu -quit ...
```

Capture the promoted menu 1080/720 (needs graphics, no `-nographics`). The capture renders
the graded 3D scene and the post-free UI separately and composites them, matching the
runtime overlay:

```powershell
... -executeMethod Sora.UI.EditorTools.CanyonHeatSceneBuilder.CaptureMainMenu -quit ...
```

Build Game Mode Select only (adds `GameModeSelect.unity` to build settings):

```powershell
... -executeMethod Sora.UI.EditorTools.MenuSceneBuilder.BuildGameModeSelectOnly -quit ...
```

Capture Game Mode Select 1080/720 (needs graphics, no `-nographics`):

```powershell
... -executeMethod Sora.UI.EditorTools.MenuCapture.EditModeCaptureGameMode -quit ...
```

Build Pause Menu only:

```powershell
... -executeMethod Sora.UI.EditorTools.MenuSceneBuilder.BuildPauseMenuOnly -quit ...
```

Capture Pause Menu 1080/720 (needs graphics, no `-nographics`):

```powershell
... -executeMethod Sora.UI.EditorTools.MenuCapture.EditModeCapturePause -quit ...
```

Build Results only:

```powershell
... -executeMethod Sora.UI.EditorTools.MenuSceneBuilder.BuildResultsOnly -quit ...
```

Capture Results 1080/720 (needs graphics, no `-nographics`):

```powershell
... -executeMethod Sora.UI.EditorTools.MenuCapture.EditModeCaptureResults -quit ...
```

Build Character Select only (also regenerates the four-pilot roster):

```powershell
... -executeMethod Sora.UI.EditorTools.MenuSceneBuilder.BuildCharacterSelectOnly -quit ...
```

Capture Character Select 1080/720 (needs graphics, no `-nographics`):

```powershell
... -executeMethod Sora.UI.EditorTools.MenuCapture.EditModeCaptureCharacterSelect -quit ...
```

Rebuild old menu scenes + roster (MainMenu now routes through the Canyon Heat builder):

```powershell
... -executeMethod Sora.UI.EditorTools.MenuSceneBuilder.BuildAll -quit ...
```

Smoke every menu screen in edit mode (exits non-zero on failure):

```powershell
... -executeMethod Sora.UI.EditorTools.MenuSmokeTest.EditModeBuild -quit ...
```

Run EditMode tests (flight sim suite):

```powershell
... -runTests -testPlatform EditMode -testResults "...\editmode.xml" -logFile "...\tests.log"
```

---

## 11. Commits

```
1cc3e43 feat(ui): reference-style pilot overview for character select
23a25e8 feat(ui): character select with portrait dossier and four-pilot roster
a3d32f9 fix(ui): make results classification times readable and unclipped
01cdaa2 feat(ui): race results screen with winner, portrait and classification
37cbc59 feat(ui): pause menu with paused-time state and key-art backdrop
9dc44b7 feat(ui): game mode selection screen with owner card art
375402e docs(ui): record Game Mode Selection scene and owner card art
cdcb648 docs(ui): record owner logo, canyon season card and wider index
796cb29 feat(ui): owner logo, canyon season preview and wider route index
60bd74d docs(ui): record simplified main menu, mountain hero and bay VFX
b761dae feat(ui): restore mountain hero, simplify main menu, brighten the bay
bbc6fc0 feat(ui): dusk canyon mood, mesas, post and composite captures
20d04a9 feat(ui): condensed-italic editorial type, hot red and reference layout
7c39d20 docs(ui): record MainMenu promotion and P0 status
55dc683 fix(ui): anchor player and season card copy to their scrims
80a1a48 feat(ui): promote the Canyon Heat showroom to MainMenu
70095f0 feat(ui): HDRI sky, mountain backdrop, lower exposure and camera pass
7fab20f feat(ui): lower camera angle and move pilot beside the sidebar
7354f96 feat(ui): tevy hangar, MiG-35, Canti pilot, lighting and dust pass
042375e feat(ui): canyon heat sidebar, character standee, 1080/720 captures
9f8c551 feat(ui): import Innerscene hangar + F-15 and build canyon blockout
452ab90 docs(ui): canyon-heat hybrid study and asset shortlist
b6491b9 feat(ui): replace Barlow with HarmonyOS Sans + Iosevka
dd3d831 docs(ui): high-fidelity editorial direction and main-menu study
...
```

Do not rewrite history. Add focused commits on `ui/menu-shell`.

---

## 12. Deliverables / captures

```
docs/mocks/mainmenu-1080.png      <- live main menu (promoted)
docs/mocks/mainmenu-720.png
docs/mocks/gamemode-1080.png      <- Game Mode Selection
docs/mocks/gamemode-720.png
docs/mocks/pause-1080.png         <- Pause Menu
docs/mocks/pause-720.png
docs/mocks/results-1080.png       <- Race Results
docs/mocks/results-720.png
docs/mocks/character-select-1080.png  <- Character Select
docs/mocks/character-select-720.png
docs/mocks/canyon-menu-1080.png   <- dev blockout before the card fix
docs/mocks/canyon-menu-720.png
docs/mocks/canyon-heat-study.png
docs/mocks/main-menu-study.png
docs/mocks/canyon-blockout.png
```

The live menu scene is `Game/Assets/_Project/Scenes/MainMenu.unity`.
The Game Mode scene is `Game/Assets/_Project/Scenes/GameModeSelect.unity`.
The Pause scene is `Game/Assets/_Project/Scenes/PauseMenu.unity`.
The Results scene is `Game/Assets/_Project/Scenes/Results.unity`.
The Character Select scene is `Game/Assets/_Project/Scenes/CharacterSelect.unity`.
The dev blockout is `Game/Assets/_Project/Scenes/CanyonHeatBlockout.unity`.
The old three scenes remain in `Game/Assets/_Project/Scenes/`.

---

## 13. First message for the next agent

> Read `docs/HANDOFF.md`, `docs/UI_AGENT_BRIEF.md`, and `docs/UI_DIRECTION.md` first.
> Work in the `ui/menu-shell` worktree. Do not touch `Sim/**`, `View/**`, `Track/**`,
> `FlightTest.unity`, `ProjectSettings`, or `Packages/manifest.json` without coordinating.
> Keep HarmonyOS Sans + Iosevka and the charcoal/yellow/red system. The owner supplied
> eight new references (Game Mode, Garage, Character Select, Friend Lobby, HUD, Pause,
> Results, Settings) — they are the authority for the full UI. P0 (Canyon Heat in
> `MainMenu`) is done; start at P1 and build the four core screens, then the missing
> screens, then the HUD, then the art pass. Verify 1080/720 and keep tests green.
