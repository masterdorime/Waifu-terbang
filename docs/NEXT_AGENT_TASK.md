# NEXT AGENT TASK — Sora Circuit GP menu UI

**Written:** 2026-12-06  
**Branch:** `ui/menu-shell`  
**Worktree:** `C:\Users\TRISTAN\.local\share\opencode\worktree\efae76\ui-menu-shell`  
**Unity:** 6000.3.29f1 (Unity 6.3 LTS) — do not change  
**Current commit:** the commit that contains this file (`git log -1 --oneline`). The previous
milestones were `2a3fd14` (hangar backdrop) and `4bd08e9` (Mixamo pose retarget).  
**Status:** Main Menu background, reference composition, owner-railing, cinematic
rendering and Settings passes are implemented. The cinematic pass adds a
`MenuAtmospherePreset`, PBR concrete/metal materials, SSAO/shadow tuning, light
probes/reflection, a depth-aware volumetric-beam approximation, dust/fog and a revised
grade. Details and URP limitations: `docs/CINEMATIC_PASS.md`. Settings is wired and in
Build Settings. The two missing screens (Friend Lobby, Garage/Aircraft Select) remain.

Read in this order:

1. `docs/HANDOFF.md` — project guardrails, screen history, build/capture commands.
2. `docs/UI_AGENT_BRIEF.md` — ownership, forbidden files, non-negotiables.
3. `docs/UI_DIRECTION.md` — art direction (PSX world, high-fidelity editorial UI).
4. `docs/ASSET_CANDIDATES.md` — imported assets and licences.
5. `CREDITS.md` — fonts, Akari, Mixamo, Poly Haven.
6. This file — the actual task queue.

---

## 0. The owner's latest request

The owner compared the current Main Menu against
`docs/reference/main-menu-owner.png` (also originally
`C:\Users\TRISTAN\Downloads\93731e5a-d03a-4b01-a21a-ff0d07ac52ef.png`). They said:

> “Doesn't really look the same from the reference — make it look almost as the reference,
> and how? Also the background is kinda ugly, the background outside the hangar; find a
> way to make it good. You can scout some other assets and use them inside the game.
> My context memory is nearing full; turn this into the next-agent task.”

The **background half is done** in the pass that added this file. The **reference-match
half is not**. This document is the handoff.

---

## 1. Current state (what is actually in the repo)

### Main Menu (`MainMenu.unity` / `CanyonHeatScreen.cs`)

- Akari is a live rigged 3D model at centre-left, `(-0.15, -0.35, -8.55)`, 4.2 m
  tall, yaw 180 with a 3° backward root pitch.
- The MiG-35 showroom jet is at `(7, 0, 2)`, yaw 245, pitch −90.
- The Main Menu pairing is pinned to **AKARI / KESTREL-07** via `MenuSession.At(0)`.
- Canti is **not** instantiated. The low-poly mountain is **not** used in `MainMenu` now.
- The old open canyon / brown rock wall visible through the bay has been replaced by an
  enclosed **concrete/steel hangar back wall and recessed bay door**.
  - Built by `CanyonHeatSceneBuilder.ApplyHangarBackdrop`.
  - Concrete texture: `Game/Assets/_Project/UI/Art/Textures/HangarConcrete008.jpg`
    (Poly Haven **Concrete Wall 008**, CC0).
  - Materials: `UI/Materials/MenuHangarWall.mat`, `UI/Materials/MenuHangarDoor.mat`.
  - Wall geometry: 94 × 32 at z 26; recessed door; jambs/head/sill; ribs; door slats;
    wall practicals; wall wash spots; a soft floor glow.
- `MenuPost.asset` now contains a **Gaussian Depth of Field**: start 22, end 60,
  max radius 2.0. The character (~6.45 m) and jet (~17 m) stay sharp; the wall (~41 m)
  softens. UI is composited after the scene grade, so it stays sharp.
- The current 1080/720 captures are:
  - `docs/mocks/mainmenu-1080.png`
  - `docs/mocks/mainmenu-720.png`
- **Owner railing/standing pass 2026-12-06:** the procedural catwalk was replaced with
  the owner-supplied **`railing.glb`** (`UI/Models/Railing/Railing.glb`, 236 renderers)
  at the platform edge, with project steel materials. The GLB is a very thin wireframe
  handrail with one end panel, so the builder adds structural top/mid rails and posts
  around it to read at menu distance. A **standing platform** was added
  under Akari at `z ≈ -8.55` with edge trim, plate seams and a hazard strip. Akari is
  scaled to **4.2 m**; the existing Mixamo **FemaleStandingPose** is used with foot-only
  planting. There is **no rail lean and no hand IK**. The head is not force-turned.
- The **blue specular orb is fixed**: stale generated `Hangar Wall Wash Cool` lights were
  being left in the scene by repeated tunes. `RemoveByName` now clears generated wall
  lights before rebuilding; the wall lamps/floor fill are re-added once, and wall/catwalk
  spots use stable names so they cannot accumulate.
- Known Main Menu artifacts:
  - The bay door still reads dark behind the jet.
  - A residual sun-shadow band is visible on the floor, though the catwalk covers most
    of it.
  - The red pylon/centreline artifact under the MiG is an asset issue (visible at the
    jet's belly).
  - The plane is a MiG-35 while the UI says **KESTREL-07**.
  - The 720 capture should be checked for the catwalk/hand alignment; the 1080 is the
    primary composition.

### Character Select (`CharacterSelect.unity` / `CharacterSelectScreen.cs`)

- Final Pilot Overview pass is complete: transparent baked portrait sheet on paper,
  head-to-knee crop, full-width grey floor line, horizontal stats, records.
- Captures: `docs/mocks/character-select-1080.png` / `-720.png`.
- The live 3D stage remains in the scene but is hidden; the UI uses the baked
  `UI/Resources/PilotPortrait.png` 4×2 sheet.

### Other screens

- Game Mode Select, Pause, Results: built and captured.
- **Settings** is built and wired (Build Settings + Main Menu route).
- **Still missing:** Friend Lobby and Garage / Aircraft Select (the existing
  `Garage.unity` is the older layout, not the owner reference).

### Tests / verification (2026-12-06)

- `CanyonHeatSceneBuilder.VerifyMainMenu`: **passed** on the committed scene (asserts the
  `Menu Catwalk` with ≥20 renderers and Akari world height ≥3.2 m).
- `MenuSmokeTest.EditModeBuild`: **passed** (`EDITMODE PASS fonts=True pilots=4`).
- EditMode suite: last completed run was **28/28** before this pass; the runner exited
  without producing a result XML during the unstable-host retry. Rerun the command below.
- UI has no NUnit assembly; use `MenuSmokeTest.EditModeBuild` and
  `CanyonHeatSceneBuilder.VerifyMainMenu`.
- A full `BuildMainMenu` previously hit host OOM. The saved scene was tuned in place
  successfully, so prefer the `Tune*` methods for Main Menu iterations.

---

## 2. The owner reference (target)

`docs/reference/main-menu-owner.png`:

- Akari is **large**, centre-left, roughly **75–80% of screen height**, head near the top,
  feet near the bottom.
- She **leans on a foreground catwalk railing** at about waist height: one hand on the top
  rail, weight on one leg, other leg relaxed/crossed, torso angled back.
- The railing has steel posts, a top and mid rail, cross braces, a hazard-striped base and
  a wet platform. It sits **between the camera and Akari** and partly occludes her legs.
- The jet is behind her right shoulder, inside a dark hangar.
- Lighting: warm key from camera-left, cool rim, warm hangar practical, soft background,
  mild depth of field. The railing catches highlights.
- UI: the existing SORA logo, AKARI pairing, stats, RACE card, season card, footer and
  player card. **Keep the UI exactly as it is.**

### Why the current shot is not the reference

1. Wrong pose: walking stance, not a rail lean.
2. No foreground catwalk/railing.
3. Character too small and too low in frame.
4. Camera is too far/high and the jet/character relationship is different.
5. Background was the open low-poly canyon; that specific complaint is now fixed by the
   enclosed wall, but the wall/door still needs polish.
6. The current real-time Akari render is flatter than the painterly reference; you can get
   the composition close, not pixel-identical.

---

## 3. Priority task queue

### P0 — Foreground catwalk / railing + reference framing — SUPERSEDED 2026-12-06

The procedural catwalk was replaced by the owner's `railing.glb` plus a standing platform
in `CanyonHeatSceneBuilder.ApplyMenuCatwalk`; applied with `TunePilot`. The notes below
describe the earlier procedural version and are retained only as fallback context.

Build the missing foreground structure in `CanyonHeatSceneBuilder`, preferably in a new
`ApplyMenuCatwalk()` / `TuneCatwalk()` method that edits the saved `MainMenu.unity` (do not
force a full rebuild unless the host has memory headroom).

Suggested composition:

- Rail between camera (z ≈ −15) and Akari (z ≈ −8.4); try z ≈ −10.2 to −9.6.
- Top rail around waist height (≈1.05–1.2 m for the 2.4 m character), mid rail, posts
  every ~2.2–2.6 m, cross braces, kick plate/base, hazard-striped base.
- A low platform/deck under the rail, dark wet metal, with restrained specular highlights
  (do **not** bring back the blown-out glossy puddle noted in HANDOFF).
- Width across the full screen, perspective converging; UI sits over it.
- Use Unity primitives and flat/steel materials; a CC0 industrial railing pack is optional,
  but procedural is likely faster and matches the art direction.
- Add a gentle contact/rim light so the top rail catches a highlight like the reference.

Then match the framing:

- Enlarge Akari to about **3.2–3.6 m** or move the camera closer/lower; aim for head near
  the top and feet near the bottom, centre-left.
- Keep the jet behind her right shoulder and the existing UI unobstructed.
- The character's feet should not be cut by the bottom bar.
- Re-capture and compare against the reference side by side.

### P1 — Leaning pose + hand-on-rail alignment — NOT USED 2026-12-06

The owner explicitly said the character does **not** need to lean on the railing. The
existing `FemaleStandingPose` is used, with `MenuPilotIdle.ConfigureStandingFeet` planting
the feet on the platform. The rail-lean IK code remains as an unused fallback.

The current clip is the wrong pose. Options, best first:

1. **Download a leaning idle from Mixamo** (`Leaning Idle`, `Standing Leaning`,
   `Leaning Against Wall`, or a female leaning idle). Import as FBX, no mesh/textures,
   retarget to Akari's existing Humanoid avatar. Replace the clip loaded by
   `CanyonHeatSceneBuilder.EnsurePilotPoseController` (or add a new clip constant).
   Record the Mixamo/Adobe terms in `CREDITS.md`.
2. **Hand-pose the existing rig** plus a small two-bone hand IK to the top rail if no
   leaning clip is available. This is the fallback, not the preferred result.
3. Add hand IK in `MenuPilotIdle`/a new component: sample `HumanBodyBones.RightHand` or
   `LeftHand`, set `Animator.SetIKPosition`/`SetIKPositionWeight` to the rail top, and
   use an elbow hint. The Animator needs an IK pass.
4. Keep the layered idle behaviour: breath, hair sway, blink and subtle head motion.
   `ApplyForCapture` must still pose the character for edit-mode captures.

### P2 — Lighting, DOF and the remaining background artifacts — MOSTLY DONE

The blue orb was a stale-light bug and is fixed. Door darkness and the residual floor
band remain as art-polish items.


- Warm key / cool rim on Akari; keep her brighter than the wall. The rail should catch a
  narrow warm highlight.
- Keep the Gaussian DOF (start 22 / end 60 / radius 2.0) or tune; never blur the UI.
- Door: it still reads as a dark void. Options: brighten the door/inset material, add a
  door track/panel detail, put a practical lamp above it, or make the door a lighter
  painted-steel surface. Do not simply flood it with light and flatten the jet.
- Blue orb on the right tevy wall: identify whether it is a tevy material specular, the
  reflection probe, or a blue fill. Try reducing tevy wall smoothness/probe intensity or
  adding a proper fixture; do not leave an unexplained glowing orb.
- Floor wedge: identify whether it is the jet's sun shadow or a foreground brace; soften it
  with a floor fill / shadow strength / sun angle change. The reference floor is dark but
  has reflected highlights, not a flat black wedge.
- Red pylon artifact under the jet: asset issue; hide the offending node if safe, or note
  it as a known art issue.

### P3 — Background polish / optional asset upgrade

The current enclosed wall is the safe answer to “the background outside the hangar is
ugly”. If the owner wants an **open bay view** instead, do **not** revive the low-poly
mountain wall. Scout a better option:

- **Poly Haven** HDRIs (CC0) for sky/lighting or a soft dusk exterior.
- **Poly Haven** models/textures (CC0), **ambientCG** textures (CC0), **Kenney** /
  **Quaternius** packs (CC0).
- **Sketchfab** CC0/CC-BY models (login required; record author and licence).
- **Unity Asset Store** free assets (login/licence; record it).
- The current concrete texture came from Poly Haven `concrete_wall_008` (CC0). Other
  candidates checked: `concrete_slab_wall_02` (board-formed, stronger lines),
  `concrete_panels` (busy corrugated), `metal_plate` (rusty diamond plate — rejected).
  `ambientCG MetalPlates006` is reachable but not used.

If an open bay is chosen, use a high-quality backdrop/HDRI with haze and DOF; keep the
hangar frame, jet and UI. Do not use Endfield art, logos or text.

### P4 — Missing screens

Build in the existing grammar and re-use `MenuSceneBuilder` patterns:

1. **Settings — DONE 2026-12-06**: `SettingsScreen` / `Settings.unity`, five tabs,
   focusable value rows, PlayerPrefs, Apply/Back; in Build Settings; Main Menu route wired.
2. **Friend Lobby** — deferred; currently a not-wired toast.
3. **Garage / Aircraft Select** - aircraft hero in a dark hangar, left thumbnail strip,
   Akari portrait crop at right, `KESTREL-07 /// INTERCEPTOR`, speed/handling/drift,
   livery swatches, `Esc BACK` / `SELECT`.

Add scenes to build settings only with owner awareness. Keep keyboard + gamepad focus
on every screen.

### P5 — Verification

- Compile via a batchmode editor method; a compiler error exits non-zero.
- `CanyonHeatSceneBuilder.VerifyMainMenu` (headless).
- `MenuSmokeTest.EditModeBuild`.
- Rerun EditMode tests; report the count (pre-3D baseline 28/28).
- Capture 1920×1080 and 1280×720; inspect:
  - UI sharp and unobstructed;
  - Akari/rail/jet sharp; wall soft;
  - no clipped text/feet;
  - no ugly exterior or black void;
  - no blue orb/floor wedge;
  - reference composition close.
- Commit only intentional files. Do **not** commit `Game/Game.slnx` or regenerated
  `*SDF.asset` font assets (Unity noise).

---

## 4. How the background pass works (for extending it)

`CanyonHeatSceneBuilder.cs`:

- `BuildInto(scenePath, ...)` builds the blockout or the Main Menu. For `MainMenu.unity`
  it skips the mountain/desert/backdrop and calls `ApplyHangarBackdrop()`.
- `TuneBackground()` opens the saved `MainMenu.unity`, removes the old canyon objects,
  rebuilds the wall/door under a `Hangar Backdrop` root, applies the DOF and saves.
- `TunePilot()` also calls `ApplyHangarBackdrop()` and `ApplyHangarPost()` so a pilot tune
  cannot reintroduce the old exterior.
- `ApplyHangarBackdrop()`:
  - `RemoveLegacyCanyon()` destroys `Canyon Wall Near/Mid/Far`, `Desert Floor`,
    `Canyon Backdrop`, `Mesa *`.
  - `EnsureHangarMaterial()` creates/loads `MenuHangarWall.mat` and
    `MenuHangarDoor.mat` from `HangarConcrete008.jpg`.
  - Builds wall, door, jambs/head/sill, slats, ribs, strip light, lamps, wash spots,
    floor fill and floor glow.
- `ApplyDepthOfField()` writes the Gaussian DOF into `MenuPost.asset`; `EnsurePost()` also
  calls it for future rebuilds.
- `AddBox()` returns the created `GameObject`; helpers parent to the `Hangar Backdrop`
  root so a re-run replaces the whole shell cleanly.

If you add the catwalk, use the same pattern: a root object (e.g. `Menu Catwalk`),
destroy/recreate on tune, parent all pieces to it.

---

## 5. Key files

| File | Why |
|---|---|
| `Game/Assets/_Project/UI/Editor/CanyonHeatSceneBuilder.cs` | Main Menu scene, Akari, pose controller, wall/door, DOF, capture. |
| `Game/Assets/_Project/Scenes/MainMenu.unity` | Live menu scene. |
| `Game/Assets/_Project/Scripts/UI/MenuPilotIdle.cs` | Akari idle/capture; add IK/lean here or in a new component. |
| `Game/Assets/_Project/Scripts/UI/CanyonHeatScreen.cs` | Main Menu UI; keep unchanged. |
| `Game/Assets/_Project/UI/Models/AnimeGirl/` | Akari FBX, Humanoid avatar, materials, `Animations/`. |
| `Game/Assets/_Project/UI/Models/AnimeGirl/Animations/MenuPilotPose.controller` | Current single-pose controller (`Pose`). |
| `Game/Assets/_Project/UI/Art/Textures/HangarConcrete008.jpg` | CC0 Poly Haven concrete texture. |
| `Game/Assets/_Project/UI/Materials/MenuHangarWall.mat` / `MenuHangarDoor.mat` | Wall/door materials. |
| `Game/Assets/_Project/UI/Post/MenuPost.asset` | ACES/vignette/grain/bloom + Gaussian DOF. |
| `Game/Assets/_Project/Scripts/UI/CharacterSelectScreen.cs` | Finished Pilot Overview. |
| `Game/Assets/_Project/UI/Editor/MenuSceneBuilder.cs` | Character Select/Garage/Results builders. |
| `docs/reference/main-menu-owner.png` | Owner's reference (not shipped art). |
| `docs/mocks/mainmenu-1080.png` | Current capture with the enclosed hangar. |
| `CREDITS.md` | Licences; add any new asset here. |

---

## 6. Commands

Unity executable:

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe"
$project = "C:\Users\TRISTAN\.local\share\opencode\worktree\efae76\ui-menu-shell\Game"
```

Apply the background to the saved scene (no full rebuild; `-nographics` is fine):

```powershell
& $unity -batchmode -quit -nographics -projectPath $project `
  -executeMethod Sora.UI.EditorTools.CanyonHeatSceneBuilder.TuneBackground `
  -logFile "$env:TEMP\opencode\hangar-backdrop.log"
```

Apply the pilot pose/lights + background (also edits the saved scene):

```powershell
& $unity -batchmode -quit -nographics -projectPath $project `
  -executeMethod Sora.UI.EditorTools.CanyonHeatSceneBuilder.TunePilot `
  -logFile "$env:TEMP\opencode\tune-pilot.log"
```

Capture the Main Menu at 1080/720 (needs graphics; **no** `-nographics`):

```powershell
& $unity -batchmode -quit -projectPath $project `
  -executeMethod Sora.UI.EditorTools.CanyonHeatSceneBuilder.CaptureMainMenu `
  -logFile "$env:TEMP\opencode\mainmenu-capture.log"
```

If the project copy of `mainmenu-1080.png` is locked, copy the temp capture manually:

```powershell
Copy-Item "$env:TEMP\opencode\mainmenu-1080.png" "docs\mocks\mainmenu-1080.png" -Force
Copy-Item "$env:TEMP\opencode\mainmenu-720.png"  "docs\mocks\mainmenu-720.png"  -Force
```

Verify / smoke / tests:

```powershell
# headless scene assertion, exits non-zero on failure
& $unity -batchmode -quit -nographics -projectPath $project `
  -executeMethod Sora.UI.EditorTools.CanyonHeatSceneBuilder.VerifyMainMenu `
  -logFile "$env:TEMP\opencode\verify-menu.log"

# menu smoke
& $unity -batchmode -quit -nographics -projectPath $project `
  -executeMethod Sora.UI.EditorTools.MenuSmokeTest.EditModeBuild `
  -logFile "$env:TEMP\opencode\menu-smoke.log"

# EditMode suite
& $unity -batchmode -quit -nographics -projectPath $project `
  -runTests -testPlatform EditMode `
  -testResults "$env:TEMP\opencode\editmode.xml" `
  -logFile "$env:TEMP\opencode\editmode.log"
```

Full `BuildMainMenu` is still available but has previously hit host OOM. Prefer tuning the
saved scene; only rebuild if you have memory headroom.

---

## 7. Constraints / do not

- Keep the Sora industrial-editorial identity: HarmonyOS Sans + Iosevka, charcoal /
  signal yellow / racing red, flat editorial panels, one hero action.
- **No Endfield artwork, logos or text.**
- No RPG/gacha stats, inventory or currencies.
- Do not edit `Scripts/Sim/**`, `Scripts/View/**`, `Scripts/Track/**`,
  `FlightTest.unity`, `HairpinTest.unity`, `ProjectSettings/**`, `Packages/manifest.json`
  or `Assets/Settings/**` without owner coordination.
- No new hues without recording UI tokens.
- Keyboard + gamepad only; mouse optional.
- No per-frame string allocations in menu code.
- Prefer CC0 assets; record CC-BY credits; confirm owner-supplied assets before release.
- The reference is an owner-supplied target, not a licence to copy Endfield.
- Do not leave a half-built catwalk or an unposed character saved in `MainMenu.unity`.

---

## 8. Definition of done for the next pass

- [x] The owner `railing.glb` is in `MainMenu.unity` at the standing-platform edge.
- [x] A standing platform with trim, seams and hazard strip is under Akari.
- [x] Akari is reference-scale (≈75% of the 1080 frame), centre-left, standing with the
      existing `FemaleStandingPose`; feet planted; no rail lean.
- [x] Breath/hair/blink still run and `ApplyForCapture` still poses the capture.
- [x] The enclosed wall/door is a lit hangar surface; the blue orb is fixed. Door darkness
      and the floor band are documented as polish.
- [x] UI unchanged, sharp and unobstructed at 1920×1080; 720 is captured.
- [x] `docs/mocks/mainmenu-1080.png` and `-720.png` recaptured.
- [ ] `VerifyMainMenu`/menu smoke/EditMode rerun on a stable host (commands in §6; the
      assertion now checks the railing model, standing platform and Akari height).
- [x] New assets credited; no `Game.slnx`/font SDF noise committed.
- [x] Focused commit on `ui/menu-shell` (not pushed/merged unless asked).

---

## 9. First message for the next agent

> You are continuing the Sora Circuit GP menu shell on `ui/menu-shell`. Read
> `docs/NEXT_AGENT_TASK.md` first, then `docs/HANDOFF.md`, `docs/UI_AGENT_BRIEF.md` and
> `docs/UI_DIRECTION.md`. The Main Menu pass is now implemented: concrete hangar wall,
> the owner's `Railing.glb`, a standing platform under Akari, the existing standing pose
> with planted feet, no rail lean, and a cleaned light set. The owner's reference is at
> `docs/reference/main-menu-owner.png`; the current capture is
> `docs/mocks/mainmenu-1080.png`. Settings is wired and in Build Settings. **Next: build
> Friend Lobby and Garage/Aircraft Select.** Then rerun `VerifyMainMenu`, menu smoke and
> EditMode tests on a stable host.
> Do not rebuild the full Main Menu if the host is memory-tight; use
> `CanyonHeatSceneBuilder.TuneBackground` / `TunePilot`. No Endfield assets, no RPG stats,
> no new hues; keep the UI sharp and unchanged. Commit only intentional files.
