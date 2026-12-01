# Sora Circuit GP — Game Design & Technical Spec

**Date:** 2026-11-29
**Status:** Design approved in conversation; awaiting written-spec review
**Next step:** implementation plan (writing-plans skill)

---

## 1. Summary

Sora Circuit GP is a 2–4 player online arcade air racer for PC. Players pilot planes through winding canyon courses at high speed. The core mechanic is **slip-angle drift**: holding a drift rotates the plane's nose ahead of its velocity vector, and the resulting slip angle charges a tiered boost. Three further layers sit on top — a sweet-spot charge band, a perfect-release window, and **Flow**, a chain state where consecutive boosts hold a persistent speed floor. Characters ("pilots") differentiate racers through three stats and one signature ultimate, presented as illustrated cards plus 3D podium models.

**Core mechanic depth:** see `2026-11-29-drift-and-flow-design.md`. The one-sentence version is a tutorial; the four layers are the game.

**One-line pitch:** *Umamusume, if the horses were planes — drift the canyon, bank the boost, take the line.*

### Non-goals

No weapons, no damage, no death, no open world, no flight-sim fidelity, no mobile, no ranked matchmaking, no career story mode.

---

## 2. Design pillars

1. **The drift is the game.** Every other system exists to make the drift legible, rewarding, and readable at speed. If a feature competes with the drift for attention, it loses.
2. **Fun solo before it is fun online.** The simulation must be genuinely enjoyable alone. Multiplayer multiplies a good game and exposes a bad one.
3. **Designed courses, generated geometry.** A human places the racing line; the machine builds the world around it. This is what makes ten courses affordable.
4. **One look, locked by a palette.** Visual cohesion comes from a single 24–32 colour palette and a quantization pipeline, not from hand-authored art per asset.

---

## 3. Scope

### In scope (v1)

- 1 course, closed loop, desert canyon theme (~6 km)
- Drift & Flow system: sweet-spot charge, three tiers, perfect release, 5-level chain (see companion doc)
- 4–6 characters, each with 3 stats and 1 ultimate
- 2–4 player online lobbies (friends-only), host-authoritative
- Solo time trial with local ghost replay
- Garage / character select / versus screen / podium results
- PSX-style low-poly rendering pipeline with global palette
- Gamepad and keyboard/mouse input

### Out of scope (v1, deliberately)

- Weapons, damage, item pickups
- Ranked matchmaking, seasons, live service
- Spectator mode, replays beyond local ghost
- Mobile, console, WebGL
- Story/career mode, character relationships, training
- Course editor shipped to players
- Audio direction beyond placeholder SFX/music hookups
- Cosmetic monetization, economy, progression unlock tables

---

## 4. Technology stack

| Layer | Choice | Notes |
|---|---|---|
| Engine | Unity **6000.3.29f1 (6.3 LTS)** | Pinned. Chosen because it is the oldest release that satisfies every critical dependency *and* is long-term supported |
| Render pipeline | URP | Custom low-res upsample pass for the PSX look |
| Input | Unity Input System | Gamepad + KB&M, rebinding-ready |
| Splines | `com.unity.splines` | Course spline evaluation |
| Netcode | Photon Fusion 2 (Host mode) | Free tier 20 CCU; costs no money to start |
| Language | C# | Flight sim written as pure functions |
| Test | Unity Test Framework (EditMode + PlayMode) | Sim determinism and track bake covered |
| VCS | git | Local repo, Unity `.gitignore` |

**Netcode exit path:** if Fusion's manual-prediction pattern proves unworkable in M2, swap to FishNet on a self-hosted VPS. The flight sim is written so that only the network adapter layer changes.

### 4.1 Version policy

> **Pin the oldest Unity release that supports every critical dependency. Upgrade only when a dependency requires it — never to chase a release.**

Why this exists, concretely:

- Unity 6.4 (the editor originally installed) reached end of support on 17 June 2026 and is **not** in Photon Fusion's supported matrix, which lists `2021.3.45 / 2022.3.45 / 6.0.x / 6.3.x`.
- Unity 7 exists only as `7000.0` **alpha**. Serialisation formats can still change, no vendor tests it, and Unity has no downgrade path.
- 6.3 LTS is supported until December 2027 (December 2028 with Enterprise/Industry) and is explicitly Fusion-supported.
- The next planned LTS is 6.7, currently in beta. Re-evaluate only once it ships stable **and** Photon lists it.

The exact patch is pinned in `ProjectSettings/ProjectVersion.txt` and must match across every machine and build agent. Version changes are one-way; treat an upgrade as a milestone, not a chore.

---

## 5. Architecture

Dependency direction: **Simulation knows nothing about rendering or networking.**

```
              ┌──────────────────┐
              │  CourseDefinition│  (data: spline, theme, rules)
              └────────┬─────────┘
                       │ bake
              ┌────────▼─────────┐
              │  TrackCompiler   │  → meshes, colliders-data, gates
              └────────┬─────────┘
                       │
┌──────────┐   ┌───────▼────────┐   ┌──────────────┐
│  Input   │──►│  FlightSim     │──►│  RaceRules   │
│ (device) │   │  pure, 60 Hz   │   │ laps, order  │
└──────────┘   └───────┬────────┘   └──────┬───────┘
                       │ state             │
        ┌──────────────┼───────────────────┤
        ▼              ▼                   ▼
┌──────────────┐ ┌─────────────┐ ┌─────────────────┐
│ NetAdapter   │ │ Renderer    │ │ HUD / UI        │
│ (Fusion)     │ │ (views)     │ │ (cards, meters) │
└──────────────┘ └─────────────┘ └─────────────────┘
```

### Modules

| Module | Responsibility | Depends on |
|---|---|---|
| `Sim.Flight` | Integrate plane state from input + profile | Nothing (pure C#) |
| `Sim.Course` | Corridor projection, wall clamp, gate crossing | Course data only |
| `Sim.Race` | Laps, checkpoints, positions, clock | Flight + Course |
| `Track.Compiler` | Spline → meshes, gate placement, prop scatter | Editor-time |
| `Track.Authoring` | Spline editing tool window | Editor-time |
| `Art.Palette` | Global palette asset, quantization helpers | Nothing |
| `Art.Pixelator` | Model/texture → PSX-style converter | Palette |
| `Net.Fusion` | Input transport, prediction, reconciliation | Sim |
| `View.*` | Cameras, VFX, HUD, screens | Sim (read-only) |

Each module must be understandable and testable without its neighbours. `Sim.Flight` in particular is a static function over structs, unit-testable with no scene.

---

## 6. Flight model

### 6.1 State

```
PlaneState {
  Vector3 position;
  Vector3 velocity;        // world space
  Quaternion orientation;
  Vector3 angularVelocity; // body space
  float boostCharge;       // 0..1 within tier
  int   boostTier;         // 0..3
  float boostTimer;        // active boost seconds remaining
  float ultimateMeter;     // 0..100
}
```

### 6.2 Step (fixed dt = 1/60)

1. **Read input** → `(pitch, roll, throttle, drift, boost, ultimate)` — analog where applicable.
2. **Angular rates.** Pitch and roll from direct input. **Yaw is bank-driven**: yaw rate ∝ bank angle, not a raw axis. This is what makes it read as flight instead of a hovering car. Drifting raises the yaw rate ceiling and lowers yaw damping, so the nose can lead further.
3. **Integrate orientation** from angular velocity. Rate-limit angular acceleration so the plane has mass.
4. **Thrust** along local forward: `a += forward * throttle * profile.maxThrust`.
5. **Drag**: `a -= (c1*|v| + c2*|v|²) * v̂`. Top speed self-limits; no hard clamp.
6. **Gravity**: `a += worldDown * profile.gravityScale`.
7. **Grip.** Decompose velocity into body-local axes (`x` right, `y` up, `z` forward):

   ```
   local     = orientation.InverseTransformDirection(velocity)
   lateral   = Vector3(local.x, local.y, 0)
   lateral  *= exp(-grip * dt)          // grip = profile.normalGrip or driftGrip
   local     = lateral + Vector3.forward * local.z
   velocity  = orientation.TransformDirection(local)
   ```

   The angle between nose and velocity **is** the slip angle. It is emergent, never scripted.
8. **Auto-level**: gentle torque aligning body-up toward world-up, scaled down while drifting and while inverted (so loops are possible but not mandatory).
9. **Charge, release, and chain**: fully specified in `2026-11-29-drift-and-flow-design.md`. Summary: charge peaks in a sweet-spot slip band, scaled by spline corner difficulty; three tiers; a ±120 ms perfect-release window upgrades payout; and consecutive boosts inside a 1.6 s window build **Flow**, a persistent speed floor. Charge is never linear in slip time.
10. **Boost payout**: release → additive forward acceleration for `tierDuration` seconds, extended by Flow.
11. **Ultimate meter**: fills from boost charge spent and from clean-lap progress. Not from raw time, so camping never charges it.

### 6.3 Collision — analytic

No mesh colliders, no PhysX, no raycasts. Project the plane into **corridor space**: `(s = arc-length index, lateral, vertical)` using the baked course sample table.

```
if (|lateral| > corridorHalfWidth(s) - planeRadius) {
    lateral = clamp(...);
    velocity -= normalComponent * (1 - wallFriction);
    boostCharge = 0; boostTier = 0;
    emit sparks; camera shake;
}
```

Rationale (this is load-bearing):

- O(1) per plane, no physics engine state
- **Deterministic and identical on every peer** — arithmetic on shared data
- Immune to tunneling at 400 km/h
- Wall-slide falls out for free: clamp the normal component, keep the tangential
- Spine/ceiling bounds are the same operation with different axes

### 6.4 Camera

Chase camera behind and above, with:
- speed-driven FOV (65° → 95°)
- damped roll follow. Roll *is* the steering feedback, so the camera must show it, not fight it
- velocity-vector lookahead so drifts read as the nose leading the trail
- slight lateral offset opposite the slip so the drift silhouette is visible

### 6.5 Tuning surface

All values live in a `PlaneProfile` ScriptableObject. **Character stats are different profiles**, not new code.

Starting values (to be felt in M1, not trusted):

| Field | Start | Meaning |
|---|---|---|
| `maxThrust` | 55 m/s² | |
| `dragLinear` / `dragQuadratic` | 0.06 / 0.0016 | top speed ≈ 380–420 km/h |
| `pitchRate` / `rollRate` | 105 / 220 °/s | |
| `yawFromBank` | 0.85 | yaw per degree of bank |
| `normalGrip` | 8.0 /s | |
| `driftGrip` | 2.2 /s | |
| `gripRampIn` / `gripRampOut` | 0.12 s / 0.18 s | drift engage/release feel |
| `maxSlipDeg` | 55° | charge scaling ceiling |
| `gravityScale` | 0.5 | flight feel without sim fidelity |

Drift-specific tuning (sweet spot, corner factor, tiers, Flow, perfect window) lives in `2026-11-29-drift-and-flow-design.md` §11. None of it is flight-model geometry; it is a curve evaluated on top of the slip value.

### 6.6 Player control scheme (racing assist)

Every successful arcade racer gives one input per result. Ace Combat's **Expert** scheme
(stick rolls, then you pitch to turn) is realistic and unplayable on a keyboard in a racing
game; its **Standard** scheme turns directly. We use Standard's readability with full
capability, via `RacingAssist`:

| Input | Action | Reference |
|---|---|---|
| A / D (stick X) | **Turn.** Steer commands a bank angle (55° at full deflection); the aircraft rolls to reach it and the bank produces yaw | Ace Combat Standard, every racer |
| W / S (stick Y) | Climb / dive | SkyDrift altitude |
| Shift | **Hard turn** — post-stall reversal (§6.7) | Wipeout airbrake, SkyDrift knife-edge |
| Space | **Speed brake** — cuts thrust, adds deceleration, breaks the Flow chain | airbrake / handbrake |
| R | Reset to spawn | — |

**Altitude hold:** with no pitch input the assist cancels vertical velocity, so the aircraft
tracks the canyon instead of slowly sinking. SkyDrift does this aggressively; we do it gently
(`assistPitchGain` 0.55).

The assist lives above the simulation. `FlightSim` still receives angular rates, so
determinism and netcode are unaffected. An **Expert toggle** (direct roll) remains possible
later as a settings option — same simulation, different mapping.

### 6.7 Post-stall reversal (Shift)

Modelled on the **Herbst maneuver (J-turn)**, not the Cobra: the Cobra returns to its original
heading, the Herbst actually reverses ~180°.

| Phase | Behaviour | Value |
|---|---|---|
| Pitch-up | nose rises to post-stall alpha (X-31 flew the Herbst at ~70°) | 72° over 0.35 s |
| Brake | the airframe becomes an air brake | 60 m/s² constant |
| Pivot | rotates about the **world vertical / velocity vector**, not body Y | 110°/s, grip 0.5 |
| Output | boost paid by **heading swept**, not time | tier per 48° / 96° / 156° |

Two implementation notes that are easy to get wrong:

- **Yaw must be a world-axis rotation.** At 72° alpha the body Y axis is near-horizontal, so a
  body-space yaw mostly rolls the aircraft and barely changes heading.
- **Pitch must be speed-guarded.** `Vector3.Angle(forward, velocity)` is meaningless at zero
  speed and would command continuous pitch, tumbling the aircraft in place.

The cost is real and intentional: you exit pointed the right way at near-zero speed. Correct
on a 180° hairpin, ruinous on a straight.

---

## 7. Netcode

**Topology:** Photon Fusion 2, Host mode. One player is authoritative. 2–4 players. Friends-only, room-code lobbies.

| Concern | Model |
|---|---|
| Own plane | Client sends `InputFrame`; host simulates; client predicts then reconciles against host snapshot |
| Remote planes | Host broadcasts snapshots at 60 Hz; clients interpolate with a ~100 ms (6 tick) buffer |
| Boost / drift tier | Client-triggered, host validated by re-simulation; mismatch → correct the client |
| Ultimate | Client requests, host validates meter + cooldown, host applies effect |
| Laps / order / clock | Host-authoritative, always |
| Mid-race join | Full state resync (position, velocity, orientation, lap state, clock) |
| Course agreement | Course content hash exchanged at lobby join; mismatch blocks start |

**Bandwidth:** ~48 B per plane per tick × 4 planes × 60 = ~11.5 KB/s downstream. Trivial.

**Prediction detail.** Fusion's built-in physics prediction targets `Rigidbody`. Our sim is custom kinematic, so we use the manual pattern: keep an input ring buffer, and on each host snapshot rewind own state to the snapshot tick and replay buffered inputs. This is the highest-risk code in the project and is scheduled in M2 against a graybox, before any content exists.

**Hard constraint:** no ability, effect, or mechanic may alter simulation timestep or global time. Anything that does desynchronizes every client. This is permanent.

---

## 8. Track toolkit

### 8.1 Data model

`CourseDefinition` (ScriptableObject, JSON-mirrorable):

- spline control points: position, bank angle, width multiplier
- closed loop flag (closed for v1 — laps)
- theme id
- gate cadence and landmark list
- seed

### 8.2 Compilation stages

| Stage | Output |
|---|---|
| Sample | Frame list at 4 m arc length: position, forward, banked up |
| Sweep | Corridor mesh: floor strip + wall base ribbon from a 2D cross-section |
| Deform | Coherent 3D world-space noise displaces walls outward/up; flat-shaded, coarse |
| Gate | Arches every N metres **and** at curvature peaks; each is also a checkpoint volume |
| Scatter | Theme-rule prop instancing along the spline, seeded |
| Backdrop | Low-poly mountain silhouette ring + dithered sky gradient |
| Bake | Mesh assets + `CourseRuntimeData` (sample table, width table, gate intervals, hash) |

### 8.3 Corridor world, not open world

The course is a winding slot canyon following the spline. Beyond the walls there is nothing, because the player can never reach it. Payoffs: no world edge to hide, no streaming, no LOD tiers, no open-world terrain budget, and distance is provided for free by a static silhouette ring plus dithered fog.

### 8.4 Readability rules (enforced as bake warnings)

- minimum curvature radius by speed tier
- gate minimum apparent angular size at expected approach speed
- high-contrast band at the wall base so the corridor edge always reads
- **no thin geometry, wire, or fences** — they alias into noise under pixelation
- a landmark object every ~800 m for orientation and for players to talk about

### 8.5 Authoring UX

A small editor tool: click to place spline points, drag to adjust, live preview, bake in seconds. Target iteration time under two minutes from "this corner is boring" to "baked and driving it". Landmarks are hand-placed on the spline — this is the anti-blandness measure that pure noise generation cannot provide.

### 8.6 Procedural prop kit

No environment asset pack is required. Props are generated or primitive-derived: rocks (noise-deformed icospheres), arches (swept profiles), pylons, towers, ruined walls, monoliths. All run through the pixelator palette. Target ~10 prop archetypes instanced hundreds of times.

---

## 9. Race rules

- 3 laps, closed loop, **rolling start** in v1 (planes start already moving; a standing start on the ground is deferred)
- Checkpoints = gate volumes ordered by arc length; crossing must be forward and in order
- Lap validation: all checkpoints in order plus finish-line crossing
- Position: lap, then checkpoint index, then distance to next checkpoint
- Clock: host-authoritative, per-player lap splits
- Countdown, race end after last finisher crosses or a timeout
- Restart without leaving the lobby
- **Soft collisions only** — walls cost speed, never destroy the plane. Racing stays continuous.

---

## 10. Characters & ultimates

### 10.1 Character definition

`CharacterDefinition`: id, display name, card art, 3D driver model reference, livery materials, `PlaneProfile` reference, ability definition, short flavour text.

### 10.2 Stats

Three stats only, each mapping to an existing flight-model value:

| Stat | Maps to |
|---|---|
| Top speed | drag coefficients |
| Grip | `normalGrip` and drift grip floor |
| Boost gain | charge rate and tier payout |

Additionally, drift-feel parameters (`sweetPeakDeg`, `sweetWidthDeg`, `perfectWindowMs`, `chainWindowMs`, `maxFlow`, `boostPayoutMultiplier`) are per-profile. **This is where characters become "chains differently" rather than "faster/slower."**

Archetypes: interceptor (fast, slippery), drifter (low grip floor, huge charge), accelerator (strong thrust, modest boost). Three stats is enough for real differentiation without a balance spreadsheet.

### 10.3 Ultimates

- One meter, one activation per race
- Charged by boost spent and clean progress
- Host-validated; effect replicates, intent does not
- Templates: Afterburner (free boost burst), Overcharge (drift charge ×2 for 4 s), Grip Override (max grip for 3 s), Wake (turbulence behind the plane that slows chasers)
- **No time-scale effects.** Ever.

### 10.4 Presentation

Card on the versus screen, portrait plus meter on the HUD, 3-frame pixel cut-in on activation, 3D driver model on the podium and in the garage. Characters never appear in the cockpit view; the plane is the racing object.

---

## 11. Art & style pipeline

### 11.1 Style: PSX-style low-poly

The reference style is low-poly geometry with tiny, point-filtered, painted textures and a restricted palette. This is a **pipeline**, not a post-processing setting.

### 11.2 Rules

| Layer | Rule |
|---|---|
| Geometry | 200–1,500 tris per prop; split/hard normals; no smoothing across creases |
| Textures | 64–256 px atlases; nearest-neighbour filtering; mipmaps off; no normal/roughness maps |
| Shading | Unlit or single directional light; shading painted into texture; no PBR |
| Palette | One global 24–32 colour palette for the entire game, with Bayer dithering for gradients |
| Post | Dither + light grade; **no bloom, SSAO, DOF** |
| Optional | Low-res render target (~480×270) point-upscaled; subtle vertex snapping, with the option to disable if it shimmers at speed |

### 11.3 The pixelator

Pipeline: repack UVs to a small atlas → bake albedo + flat light into the atlas → quantize to the global palette → ordered dither gradients → export with point filtering and split normals.

The global palette is the cohesion mechanism: a supplied plane, a generated cliff, and a supplied driver model all read as one world because they share exact swatches.

### 11.4 Asset sourcing

| Asset | Source | Effort |
|---|---|---|
| Planes | **Supplied by project owner** | Low: palette pass |
| Pilot driver models | **Supplied by project owner** | Low: palette pass |
| Environment props | **Procedural prop kit** | One-time tool |
| Terrain, cliffs, sky | Fully procedural | Zero art |
| Textures | Palette + dither generation | Near zero |

---

## 12. Content plan

**Course 1 — desert canyon.** Chosen for the strongest silhouettes, the cheapest prop set (rock, arch, pylon), and a warm palette that makes cool-coloured boost VFX read at distance. Later themes re-skin the same toolkit: alpine, volcanic, ruined temple.

Name, layout, and landmark list to be authored in M3.

---

## 13. Milestones

| # | Milestone | Est. | Gate |
|---|---|---|---|
| M0 | Bootstrap: project via CLI, URP, packages, folders, git | 0.5 wk | Editor opens, builds a player |
| M1 | **Feel core**: flight sim, slip-angle drift, sweet spot, tiers, perfect release, Flow chain, graybox corridor, debug HUD | 1.5–2 wk | **"Does chaining feel like the thing I want to do every corner?" If no, stop.** |
| M2 | **Online**: Fusion, 2–4 lobbies, prediction on graybox | 1–1.5 wk | **Racing a friend feels right** |
| M3 | **Track toolkit v1**: spline editor, corridor gen, gates, analytic collision, canyon theme, bake | 1.5–2 wk | A generated 6 km course is raceable |
| M4 | **Race rules**: laps, checkpoints, positions, results, restart | 1 wk | 3-lap race, 4 players, end to end |
| M5 | Characters + ultimates + garage/podium | 1–1.5 wk | Two characters play differently |
| M6 | Pixelator + art pass: palette, quantization, props, post | 1.5 wk | Screenshots match the reference |
| M7 | Meta & polish: menus, cards, options, audio, ship a build | 1.5–2 wk | A friend installs and plays |

**Vertical slice** = M0–M4: one generated course, four players, no art. **~9–11 weeks** total.

---

## 14. Risk register

| Risk | Impact | Mitigation |
|---|---|---|
| Drift is not fun | Fatal | M1 hard gate before any content is built; tuning is all data |
| Netcode prediction feels bad | High | M2 on graybox, before content; FishNet exit path preserved |
| Procedural courses feel samey | High | Hand-placed landmarks every ~800 m; readability validation rules |
| Visual incoherence across assets | Medium | Single global palette; quantization is mandatory |
| Pixelation shimmers at speed | Medium | No thin geometry; chunked silhouettes; vertex snap optional |
| Fusion manual prediction complexity | Medium | Isolated in `Net.Fusion`; sim is pure and tick-clean |
| Disk space (43 GB free) | Low | Generated assets, no texture packs; Library excluded from VCS |
| Quality bar creep in M6 | Low | Style is locked by palette; polish stops at "matches reference" |

---

## 15. Verification strategy

- **Sim determinism:** run identical input sequences twice → identical state hash. Unit test, no scene.
- **Drift and Flow:** charge arithmetic, perfect-window boundaries at 119/120/121 ms, chain rules at 1.59/1.61 s, and a scripted anti-snake test asserting that wiggling on a straight earns strictly less charge per metre than a corner traversal. See `2026-11-29-drift-and-flow-design.md` §13.
- **Sim invariants:** no NaN, no unbounded speed, boost tier arithmetic, corridor clamp idempotence.
- **Track bake:** golden-hash test on compiled course data; readability rules emit failures on a deliberately bad test course.
- **Flight feel:** played, not tested — M1 gate is a human judgement call, recorded as a decision.
- **Multiplayer:** two headless builds driven by scripted input via the Unity CLI; compare host and client state within tolerance. Plus real 2–4 player sessions.
- **Visual:** CLI play/capture screenshots at each milestone for scoreboard-able progress.

---

## 16. Open decisions (deferred, not blocking)

- Plane roster: supplied by owner; count and stat spread in M5
- Ultimate ability final set
- Audio direction and music
- Input rebinding UI scope
- Progression/unlocks: undecided whether any exist in v1
- Monetization: none
- Post-launch: additional themes, ranked mode, async ghosts (near-free given sim determinism), mobile port

---

## 17. Definition of done (v1)

A stranger installs a build, picks a character, joins a friend's lobby by room code, races three laps through a generated canyon at 400 km/h, **learns that chaining boosts makes them visibly faster**, fires one ultimate, sees a results podium with their pilot model, and wants to do it again.
