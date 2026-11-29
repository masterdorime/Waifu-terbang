# Drift & Flow — Deep Design

**Date:** 2026-11-29
**Companion to:** `2026-11-29-sora-circuit-gp-design.md`
**Status:** Proposed; pending review

---

## 1. Why this document exists

The main spec says "slip-angle drift charges a tiered boost." That sentence is a tutorial, not a mechanic. Every game that made drift-to-boost its core identity stacks three to five systems on top of it, and they each solve a different problem. This document captures what those systems teach and specifies the version we build.

**Design goal:** a player who learns the drift should feel the difference between "I drifted" and "I chained." The gap between those two players must be large, readable, and never feel arbitrary.

---

## 2. Research summary

| Game | System | Lesson taken |
|---|---|---|
| Mario Kart 8 | Frame-tick charge counter; drift *angle* sets charge rate; three spark tiers; inside/outside drift variants | Tiers plus a charge-rate modifier tied to *how* you drift, not only how long |
| Mario Kart DS | "Snaking" — rapid wiggle charging on straights | Cautionary tale. Nintendo deliberately flattened it later because it became mandatory. Any charge system gets farmed on straights unless designed against |
| Crash Team Racing | Boost **reserves**: chained power-slides fill an invisible tank that holds a raised speed floor and upgrades the fire state; good/great/**perfect** release timing yields more reserves | The deepest published version. **Chaining converts into a persistent speed floor.** Plus a per-boost timing window |
| SkyDrift / Infinity | Boost from flying low and acrobatically; Infinity adds brake-to-drift that builds boost; Speed Race rings passed **in succession multiply speed** | The only real plane-racer precedent. Confirms aerial racing wants a dedicated drift input and a consecutive-gate multiplier |
| Mobile drift games (Speed Drifters, Drift Hunters, Real Drift) | Combo multiplier plus **proximity multiplier**; combo resets if the gap between drifts exceeds ~1 s; points scale with angle and speed | Chain windows are measured around one second. Proximity is a legitimate second multiplier |
| Burnout Crazy Drift | Boost for holding a **sweet-spot angle** mid-drift | Charge should peak in a band, not scale linearly with slip |

**Synthesis:** four independent skill layers, not one.

---

## 3. The four layers

| Layer | Question the player answers | Skill |
|---|---|---|
| **L1 Charge** | How hard and how well am I holding the slip? | Aim and hold |
| **L2 Release** | Did I let go at the right instant? | Timing |
| **L3 Flow (chain)** | Can I boost again before the window closes? | Rhythm and line planning |
| **L4 Line** | Am I on the ideal line, and can I use altitude? | Reading |

Each layer is arithmetic over values the flight model already produces: slip angle, speed, elapsed time, and spline curvature. No new physics, no new state machines in the network layer.

---

## 4. L1 — Charge

### 4.1 Slip

Computed in body space from the grip step:

```
localVel  = orientation.InverseTransformDirection(velocity)
slipYaw   = atan2(localVel.x, localVel.z)   // nose leading velocity, horizontally
slipPitch = atan2(localVel.y, localVel.z)   // vertical slip (nose-high/low)
slipDeg   = |slipYaw|
```

An earlier spec draft assumed charge grows with slip. Research says otherwise: **the sweet spot is the mechanic.**

### 4.2 Sweet-spot curve

```
sweet(s) = clamp(1 - ((|s| - peakDeg) / widthDeg)², 0.15, 1.0)
```

with `peakDeg = 38`, `widthDeg = 30`. Peak at 38° of slip; near-zero reward below ~10° and above ~68°. Over-rotating is visibly *worse*, which teaches the band in about three corners.

The HUD renders this as a ring around the reticle: charge band in the middle, "too shallow" inside, "over-rotated" outside.

### 4.3 Corner factor — the anti-snake mechanism

The course spline already knows its curvature at every arc-length sample. Normalise against a reference "medium corner" curvature:

```
cornerFactor = clamp(0.55 + 0.90 * (κ / κ_ref), 0.55, 1.45)
```

- dominant straight: 0.55×
- medium corner: ~1.0×
- tight hairpin: 1.45×

Consequence: **farming charge on a straight is roughly 40 % slower than earning it through a corner, while still costing speed to the slip.** Snaking is not prohibited by a rule; it is strictly inferior. That is the correct fix, because rules players can't see feel like bugs.

### 4.4 Charge rate

```
rate = (sweet × cornerFactor × speedFactor) / tierTime
charge += rate * dt
speedFactor = clamp(speed / profile.topSpeed, 0.5, 1.15)
tierTime = 0.9 s
```

### 4.5 Tiers

| Tier | Charge required | Spark colour | Boost duration | Boost accel |
|---|---|---|---|---|
| 1 | 1.0 | Cyan | 1.0 s | 18 m/s² |
| 2 | 2.0 | Amber | 1.6 s | 26 m/s² |
| 3 | 3.2 | Magenta | 2.4 s | 36 m/s² |

Past tier 3, charge rate decays at ×0.5 per additional second and no further payout accrues. This bounds corner-holding and prevents "hold one hairpin forever" degenerate lines.

### 4.6 Vertical drift

Vertical slip above 15° is legal and charges at `0.8 ×` rate. Situational alternative line through descending or ascending corners, not a dominant one.

---

## 5. L2 — Perfect release

On release, if the time since crossing the current tier threshold is **≤ 120 ms** (≈7 frames at 60 Hz), the payout upgrades one tier and the player sees `PERFECT`.

Perfect can only fire at a tier boundary, so it is inseparable from L1 and cannot be spammed independently.

---

## 6. L3 — Flow (the chain)

This is the CTR reserves idea, adapted.

### 6.1 Rules

- Releasing a boost opens a **1.6 s chain window**
- Beginning another boost inside that window increases Flow by 1, up to **5**
- Flow **resets to 0** on: window expiry, wall contact, or hard braking
- Wall contact also clears current charge and pending tier

### 6.2 Effects

```
speedFloor = profile.topSpeed * (1 + 0.025 * flow)      // +12.5 % at Flow 5
boostDuration *= (1 + 0.08 * flow)                       // +40 % at Flow 5
```

The speed floor is applied as additive thrust whenever current speed is below it, so it never accelerates the player upward on its own — it prevents the *drain* that happens between boosts. That distinction matters: a floor rewards continuity, while a top-speed bonus rewards burst.

### 6.3 States and feedback

| Flow | Name | Flame colour |
|---|---|---|
| 0 | Inert | white-blue |
| 1 | Ember | red |
| 2 | Burn | amber |
| 3 | Blaze | orange |
| 4 | Afterburn | magenta |
| 5 | Overdrive | cyan-white |

Engine flame colour plus five HUD pips plus a thin arc showing the remaining chain window. Colour alone is not sufficient feedback; the arc is what makes the window legible.

### 6.4 Why this is the right depth

A chained player never drops to base speed and gains ~4 s a lap over a player who boosts opportunistically. That is a skill gap you can *see*, not one buried in a stat page. It also gives the PSX art budget a gift: fire colour is free, unmistakable, and reads at distance in multiplayer.

---

## 7. L4 — Line reading

### 7.1 Gate precision

Passing within 20 % of a gate's centre adds `+0.25` charge and shows `CLEAN`. This is SkyDrift's consecutive-rings idea using geometry we already generate, with no new input.

### 7.2 Altitude

Using vertical drift (4.6) on corners with elevation change. No extra system — it is the same charge path with a multiplier.

---

## 8. Feedback and HUD

| Element | Purpose |
|---|---|
| Charge ring with sweet-spot band | Teaches the band without a tutorial |
| Wingtip sparks, three colours | Tier at a glance, peripheral-vision readable |
| `PERFECT` / `CLEAN` popups | Confirms timing judgements |
| Flow pips + chain-window arc | Makes the chain state legible and urgent |
| Engine flame colour | Chain state readable from another player's screen |
| Charge whine pitch, engine layering | Audio axis for the same information |

---

## 9. Character differentiation

Drift behaviour is where characters stop being "faster/slower" and become "chains differently." Profile fields:

| Field | Effect |
|---|---|
| `chargeRateMultiplier` | Overall charge speed |
| `sweetPeakDeg` / `sweetWidthDeg` | Where and how wide the sweet spot is |
| `cornerFactorBias` | Shifts reward toward technical corners |
| `perfectWindowMs` | Timing forgiveness |
| `chainWindowMs` | Chain generosity |
| `maxFlow` | Chain headroom |
| `boostPayoutMultiplier` | Burst vs continuity tradeoff |

| Archetype | Character | Feel |
|---|---|---|
| Interceptor | narrow sweet spot, high floor, low charge rate | Rewards precision, punishes sloppiness |
| Drifter | wide sweet spot, `maxFlow` 6, long chain window | Rewards volume and rhythm |
| Accelerator | fast tier build, short boost duration, lower floor | Rewards fast re-entry, weak in long chains |

---

## 10. Anti-degenerate rules

| Exploit | Defence | Type |
|---|---|---|
| Snaking on straights | corner factor 0.55× + slip costs speed + drift commits a turn radius | Economic |
| Holding one corner forever | tier cap, then charge decay | Hard rule |
| Chain farming with a long window | 1.6 s window; breaks on wall and brake | Hard rule |
| Vertical drift dominance | 0.8× charge multiplier | Economic |
| Perfect-release spam | perfect only fires at a tier boundary | Structural |
| Sitting at Flow 5 by never boosting | Flow requires boosting to maintain; floor alone does not charge it | Structural |

Economic defences are preferred: they preserve player agency and cannot feel like a bug.

---

## 11. Tuning table (starting values — feel them, don't trust them)

| Field | Start |
|---|---|
| `sweetPeakDeg` | 38° |
| `sweetWidthDeg` | 30° |
| `sweetFloor` | 0.15 |
| `cornerFactorMin` / `Max` | 0.55 / 1.45 |
| `tierTime` | 0.9 s |
| `tierThresholds` | 1.0 / 2.0 / 3.2 |
| `overholdDecay` | ×0.5 per second |
| `perfectWindowMs` | 120 |
| `chainWindowMs` | 1600 |
| `maxFlow` | 5 |
| `flowFloorPerLevel` | 0.025 |
| `flowDurationPerLevel` | 0.08 |
| `verticalDriftChargeMult` | 0.8 |
| `gatePrecisionRadius` | 0.20 of gate half-width |
| `gatePrecisionCharge` | 0.25 |

---

## 12. Failure modes to watch during M1

| Symptom | Likely cause | Action |
|---|---|---|
| Players ignore Flow | Window too tight, or the reward is invisible | Lengthen window, strengthen flame feedback |
| Flow is mandatory and oppressive | Floor too strong, or chain window too forgiving | Lower `flowFloorPerLevel`, shorten window |
| Sweet spot feels random | Band too narrow, or HUD band unclear | Widen, increase ring contrast |
| Drifting feels like a car, not a plane | Bank-driven yaw too weak relative to input yaw | Raise `yawFromBank`, lower direct yaw |
| Nobody uses vertical drift | 0.8× too harsh | Raise toward 0.9, or add a corner archetype that requires it |
| Boosting feels like a cutscene | Payout too long, or camera FOV punch too strong | Shorten tier 3, soften FOV |

---

## 13. Verification

| Test | Method |
|---|---|
| Charge arithmetic | Unit test: known slip/curvature/rng-free sequence produces expected tier at expected tick |
| Determinism | Same input replay twice → identical state hash including `charge`, `flow` |
| Perfect window | Boundary tests at 119 ms, 120 ms, 121 ms |
| Chain rules | Test harness: boost at 1.59 s and 1.61 s after release |
| Anti-snake | Scripted wiggle input on a straight must earn strictly less charge per metre than a scripted corner traversal on the same course |
| Netcode | Host and client agree on tier and Flow for a scripted input sequence |

The anti-snake test is the important one: it turns a design intention into a regression guard.

---

## 14. Cut from v1

Barrel-roll drifts, drafting/turbulence chains, drift-charged ultimates beyond a single meter, proximity multipliers against other planes. All are additive later; the simulation supports them and none is load-bearing.
