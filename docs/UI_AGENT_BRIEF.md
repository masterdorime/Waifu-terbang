# UI/UX Agent Brief — Sora Circuit GP

You are the UI/UX owner for this project. Read this whole file before touching anything.

---

## 1. The game, in one paragraph

Sora Circuit GP is a **2–4 player online arcade air racer for PC**. Players fly racing jets through a desert canyon at ~400 km/h. The core mechanic is a **post-stall reversal** (a Herbst/J-turn) bound to `Shift`, plus a speed brake on `Space`. Characters are not cockpit occupants — each character is the *identity of an aircraft*, shown on cards, in the garage and on the podium.

Aesthetic: **PSX-style low-poly**, 32-colour palette, dithering, no PBR, no bloom.

Target: a modern Grand Prix identity with Japanese industrial graphic design. Not cyberpunk, not neon, not gradient-glass.

---

## 2. Repository and environment

| | |
|---|---|
| Repo | https://github.com/masterdorime/Waifu-terbang |
| Project path | `Game/` (Unity project inside the repo) |
| Unity | **6000.3.29f1 (6.3 LTS) — must match exactly** |
| Render pipeline | URP 17.3.0 |
| Input | Input System 1.20.1 |
| Latest verified state | 28/28 EditMode tests passing |

**Never change the Unity version. Never assign `Assets/ThirdParty/VNTG/Renderers/VNTG_RPAsset`** — it is broken (all four renderer references are missing) and anything using it renders black. The correct pipeline asset is `Assets/Settings/PC_RPAsset`.

---

## 3. What you own

Create and edit **only** these:

```
Game/Assets/_Project/Scripts/UI/**          (you may replace DebugHud.cs)
Game/Assets/_Project/UI/**                  (new folder: prefabs, sprites, fonts)
Game/Assets/_Project/Scenes/MainMenu.unity
Game/Assets/_Project/Scenes/CharacterSelect.unity
Game/Assets/_Project/Scenes/Garage.unity
Game/Assets/_Project/Scenes/Results.unity
Game/Assets/_Project/Tests/EditMode/UI/**   (new subfolder for your tests, if any)
```

## 4. What you must NOT touch

```
Game/Assets/_Project/Scripts/Sim/**         flight simulation — read only
Game/Assets/_Project/Scripts/View/**        runner, camera, course — gameplay owner
Game/Assets/_Project/Scripts/Track/**       track compiler — gameplay owner
Game/Assets/_Project/Scenes/FlightTest.unity
Game/Assets/_Project/Scenes/HairpinTest.unity
Game/Assets/Editor/FlightSceneBuilder.cs
Game/Assets/_Project/Tests/EditMode/FlightSimTests.cs
Game/Packages/manifest.json
Game/ProjectSettings/**
Game/Assets/Settings/**                     URP pipeline assets
Game/Assets/ThirdParty/VNTG/**              PSX shader pack — don't reconfigure
Game/Assets/_Project/Art/Palette/**         shared palette files — read only
```

**One rule that prevents almost every merge conflict:** `PlaneProfile`, `PlaneState`, `FlightSim` and `RacingAssist` are a read-only contract. You *read* their public fields; you never edit them. If you need another value exposed, ask the gameplay owner.

---

## 5. Read these first (they are the art direction)

- `docs/art/PALETTE.md` — the 32-colour palette, the 3 emissive signals, and the rules
- `docs/art/palettes/sora-32.gpl` — the actual swatches
- `docs/reference/UI_REFERENCES.md` — Endfield analysis + Grand Prix information architecture + per-screen hierarchy
- `docs/reference/CHARACTER_PRESENTATION.md` — how a character becomes an aircraft's identity

Do not invent a second visual language. If a colour is not in the palette, it is a bug.

---

## 6. Tech decisions already made for you

| Topic | Decision |
|---|---|
| UI framework | **uGUI + TextMeshPro**. UI Toolkit is acceptable for menus only; runtime world-space HUD must be uGUI |
| Canvas | `Screen Space - Overlay` for menus, `Screen Space - Camera` for the HUD. Reference resolution 1920×1080, `Scale With Screen Size`, match 0.5 |
| Input | **Keyboard + gamepad. Mouse is optional, never required.** Every menu must be fully navigable with arrows/WASD + Enter/Esc |
| Fonts | Pixel-friendly, no thin weights. You must verify the **app-embedding licence** of any font you add and record it in `CREDITS.md` |
| Numerals | Tabular. Timing that jitters is unreadable |
| Corner radius | 0–2 px |
| Dither | 2×2 ordered on any HUD gradient, to match the world renderer |
| Animation | 80–120 ms state changes, no bounce, no parallax |

---

## 7. What to build, in priority order

### 7.1 Race HUD (do this first — it is the game)

The HUD is the drift instrument, not decoration. The player must be able to read charge state **while looking at the corner**, not at a corner of the screen.

Read from the runner each frame:

```csharp
var s = runner.Current;          // PlaneState
// s.charge            float  accumulated tier units 0..tier3Threshold
// s.tier              int    0..3
// s.flow              int    0..5   (chain level)
// s.chainTimer        float  seconds left in the chain window
// s.ultimateMeter     float  0..100
// s.IsBoosting        bool
// s.boostTimer        float  seconds
// s.pivoting          bool   reversal active
// s.alphaDeg          float  angle between nose and velocity (0..90+)
// s.headingSweptDeg   float  degrees swept this reversal
// s.Speed             float  m/s  (multiply by 3.6 for km/h)

var p = runner.profile;          // PlaneProfile
// p.tier1Threshold / tier2Threshold / tier3Threshold
// p.chainWindowMs, p.sweetPeakDeg, p.sweetWidthDeg, p.maxFlow
// p.assistMaxBankDeg, p.pivotYawRate

runner.SlipDeg                    // float, 0..180
```

Required elements, and why:

| Element | Purpose |
|---|---|
| **Charge ring around the reticle** with a lit band at the sweet-spot slip angle | teaches "hold the slip here" without a tutorial |
| **Tier colour** (cyan → amber → magenta) on the ring and wingtip sparks | tier state at a glance |
| **Flow pips + chain-window arc** | makes the chain state urgent and legible |
| **Reversal state indicator** (e.g. `REVERSAL` + heading swept) | the Shift move must have feedback |
| Position / lap / gap | top-left or top-right, quiet, broadcast-style |
| Speed + boost timer | peripheral, small |

**Hard UI rule:** the HUD uses the *neutral* ramp and signal yellow. It never uses the canyon's sand/terracotta colours — that is what keeps it readable over bright ground.

### 7.2 Main menu
One mark, one verb (`RACE`), the current character/aircraft pairing as a large composed image, secondary routes small in a corner.

### 7.3 Character select
Full-height character + their aircraft; roster strip; three stats + drift profile line + ultimate name.
Reference: Endfield "Max Potential Showcase" (model in a place, nameplate + portrait anchored to a corner).

### 7.4 Garage
Aircraft at three-quarter angle, pilot at the nose, livery swatches and drift-profile chips along one edge.

### 7.5 Versus / lobby
2–4 pairings opposed horizontally; room code + player slots + ready state; course name and a one-line description.

### 7.6 Results
Finishing order with the winner's plane and pilot composed as a podium image; gap column; best lap + peak Flow.

---

## 8. Non-negotiables

1. **No new colours.** Everything comes from `sora-32.gpl` plus the three emissive signals.
2. **No bloom, no SSAO, no DOF, no glass-blur cards.** The renderer is PSX; the UI must belong to it.
3. **No layout that requires a mouse.** Keyboard and gamepad only.
4. **Allocation-free per frame.** Cache strings and rebuild them at ~10 Hz, not every `OnGUI`/`Update`. String interpolation in `OnGUI` is what caused the last stutter bug.
5. **Don't break the build.** If EditMode tests go red, fix it before you commit.
6. **Don't touch a scene you don't own.**

---

## 9. Definition of done

- [ ] HUD readable over the brightest sand at 400 km/h — check contrast, not vibes
- [ ] All three tier colours distinguishable from each other **and** from sandstone
- [ ] Every screen navigable with keyboard only, and with a gamepad
- [ ] Runs at 1920×1080 and 1280×720 without clipping
- [ ] No per-frame string allocation in HUD code
- [ ] New font/asset licences recorded in `CREDITS.md`
- [ ] `Window → General → Test Runner → EditMode → Run All` still green
- [ ] Committed in small, focused commits on your own branch

---

## 10. Process

1. Work in your **own branch** (`ui/…`), never directly on `main`.
2. Commit small and often; Unity scene merges are painful and small commits are the only defence.
3. If you must change a shared file (`manifest.json`, `ProjectSettings`, `Assets/Settings`), say so before doing it — the gameplay owner also touches those.
4. Report back with: what you built, which files, what's still placeholder, and any value you need exposed from the simulation.
