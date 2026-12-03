# HANDOFF — Sora Circuit GP UI/UX

**Written:** 2026-12-03
**Branch:** `ui/menu-shell`
**Worktree:** `C:\Users\TRISTAN\.local\share\opencode\worktree\efae76\ui-menu-shell`
**Unity:** 6000.3.29f1 (6.3 LTS) — do not change
**Latest commit at handoff:** `70095f0`; the P0 promotion commit follows the handoff doc.
**P0 status:** done — `MainMenu.unity` is the Canyon Heat scene (see §3, §9).

Read this before touching anything. Then read:

1. `docs/UI_AGENT_BRIEF.md` — ownership, forbidden files, non-negotiables.
2. `docs/UI_DIRECTION.md` — the current art direction: PSX world, high-fidelity editorial UI.
3. `docs/ASSET_CANDIDATES.md` — imported assets, licences, fallbacks.
4. `docs/mocks/README.md` — the HTML concept, the 3D blockout, captures.
5. `CREDITS.md` — fonts and 3D placeholder licences.

---

## 1. The one-paragraph state

The menu shell exists as code-driven uGUI. The current visual target is
`CanyonHeatBlockout.unity`: tevy hangar geometry, MiG-35, Canti as a 3D pilot, a low-poly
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
| `MainMenu.unity` | `CanyonHeatScreen` | **Live main menu** — Canyon Heat showroom, promoted 2026-12-03. |
| `CharacterSelect.unity` | `CharacterSelectScreen` | Older layout. Needs the new reference pass. |
| `Garage.unity` | `GarageScreen` | Older layout. Needs the new reference pass. |
| `Results.unity` | `ResultsScreen` | Older sample table. Needs the new reference pass. |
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

- `CanyonHeatScreen.cs` — SORA mark, RACE panel, heat ladder, current pairing,
  stat pips, flow state, player/season cards, bottom nav.
- `CanyonHeatSceneBuilder.cs` — one build body (`BuildInto`) used for both
  `CanyonHeatBlockout.unity` and `MainMenu.unity`; imports GLBs, fits/normalises models,
  builds lights, sky, mountain, floor, dust, reflection probe. Also has
  `VerifyMainMenu` (headless scene assertions) and 1080/720 captures for both scenes.
- `GltfImportSmoke.cs` — verifies GLB imports.
- `CanyonMaterialInspect.cs` — logs material/shader/texture assignments.
- `MenuSceneBuilder.cs` — builds Character Select / Garage / Results and the roster
  asset. `BuildMainMenu` now delegates to `CanyonHeatSceneBuilder` so `BuildAll`
  cannot regress the promoted menu.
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
- Tier/flow: cyan `#40D8E0`, amber `#F0A020`, magenta `#E048C0`.
- No new hues without recording them as UI tokens.
- Yellow is a verb. Red is not the focus state.

**Type**

- **HarmonyOS Sans** — headings, body, UI, logo. Free commercial/embedding under the
  HarmonyOS Sans Fonts License; credit required, no modification.
- **Iosevka** — numbers, telemetry, IDs, key caps. SIL OFL 1.1.
- **Novecento Sans Wide** — not used. Free styles are desktop-only; app embedding needs
  a paid licence. Do not embed the free files.
- **Barlow / Barlow Condensed** — removed from the project. Do not reintroduce.
- **SF Mono / SF Compact** — Apple-proprietary; do not use.

**Layout / materials**

- One hero action, one quiet index. Large quiet dark fields.
- Flat editorial panels, 1px rules, cut/angled corners, contour/halftone/dither motifs.
- No rounded glass cards, no bloom on the PSX world.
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
| Canti | `Game/Assets/_Project/UI/Models/Canti/scene.gltf` | CC-BY-4.0 | Imported. Credit in `CREDITS.md`. Used as pilot placeholder. |
| Low-poly mountain | `Game/Assets/_Project/UI/Models/MountainLowPoly.glb` | User-supplied; confirm | Imported. Outside the bay. |
| Goegap HDRI | `Game/Assets/_Project/UI/Art/Sky/goegap_4k.hdr` | CC0 | Imported. Skybox at `UI/Materials/MenuSky.mat`. |
| Innerscene F-15 / hangar | `UI/Models/F15Eagle.glb`, `AircraftHangar.glb` | CC0 | Imported fallbacks; not in the current scene. |
| Akari standee | `UI/Art/AkariStandee.png` | Owner-supplied reference | Not used now; kept for reference. |

### Fonts

```
Game/Assets/_Project/UI/Fonts/HarmonyOS_Sans_Regular.ttf
Game/Assets/_Project/UI/Fonts/HarmonyOS_Sans_Medium.ttf
Game/Assets/_Project/UI/Fonts/HarmonyOS_Sans_Bold.ttf
Game/Assets/_Project/UI/Fonts/HarmonyOS_Sans_Black.ttf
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
- MiG/Canti models need pitch −90° to stand/lie correctly; the builder handles this with
  `FitTo`.
- Canti is a low-poly robot, not a final pilot. It is a placeholder.

---

## 7. Current visual status / known problems

- `CanyonHeatBlockout` has a low camera, Canti near the sidebar, MiG-35 on the apron,
  tevy hangar structure, mountain and sky through the bay.
- The floor still has a hot white patch from point lights/reflection. Needs exposure/color
  grading and a darker, rougher floor or planar reflection.
- Tevy materials are flat because textures were stripped. The hangar reads as clean grey
  structure rather than a detailed PBR hangar.
- Reflection is a realtime reflection probe, not planar. The reference wants a wet-floor
  mirror.
- Dust is subtle; no light shafts/volumetric cones yet.
- The season thumbnail is a flat block. The bay has no foreground gantry detail.
- UI is uGUI and uses simple rectangles; the reference’s angled/cut panels, exact spacing,
  gradients and dither are not fully implemented.
- At 1280×720 the UI fits but small labels are tiny; verify and adjust.
- `MainMenu.unity` is now the Canyon Heat scene. The old `MainMenuScreen` code is still
  in the repo but no longer attached to any scene.
- No Game Mode, Friend Lobby, Pause, or Settings scenes.
- No real in-game HUD; `DebugHud` is the IMGUI placeholder in gameplay scenes.

---

## 8. The new owner references (2026-12-03)

These eight images are the new authority for the full UI. They are more conventional
“game UI” than the earlier Endfield-style sidebar: dark charcoal background, one yellow
selected/action state, red slash accent, white text, small caps, thin rules, angled/cut
cards, and photographic hangar/canyon backdrops. Keep HarmonyOS Sans + Iosevka and the
charcoal/yellow/red system, but adopt this screen grammar.

### 8.1 Game Mode Selection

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

### 8.3 Character Select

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

### 8.6 Pause Menu

- Header `Pause Menu`.
- Huge `PAUSED` left; hangar/jet background.
- Vertical list: `RESUME` (gold), `RESTART`, `CONTROLS`, `SETTINGS`,
  `RETURN TO LOBBY`, `MAIN MENU`.
- Footer: `Esc BACK`, `Enter SELECT`.
- Pause should use unscaled time and not touch gameplay state without coordination.

### 8.7 Race Results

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

**P1 — Build the four core screens in the new reference grammar**
- Character Select: large portrait, roster strip, bio, stats, nameplate.
- Garage / Aircraft Select: aircraft hero, left thumbnail strip, pilot portrait, stats,
  livery swatches.
- Results: winner block, best lap/avg speed/drift time, classification with gaps.
- Main Menu: keep the Canyon Heat sidebar as the entry, or adapt to the new header/card
  system. The owner’s latest references use a header + content card system; unify with the
  current sidebar rather than maintaining two languages.

**P2 — Add the missing screens (confirm ownership first)**
- Game Mode Selection.
- Friend Lobby.
- Pause Menu.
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

Capture the promoted menu 1080/720 (needs graphics, no `-nographics`):

```powershell
... -executeMethod Sora.UI.EditorTools.CanyonHeatSceneBuilder.CaptureMainMenu -quit ...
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
docs/mocks/canyon-menu-1080.png   <- dev blockout before the card fix
docs/mocks/canyon-menu-720.png
docs/mocks/canyon-heat-study.png
docs/mocks/main-menu-study.png
docs/mocks/canyon-blockout.png
```

The live menu scene is `Game/Assets/_Project/Scenes/MainMenu.unity`.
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
