# MOTION_REFERENCES

Scope: the drift rhythm, chaining, camera behaviour, and the visual/audio feedback that makes each phase legible. This is the document that protects the game's core.

Target rhythm: **Initiate → Sustain → Build Charge → Release → Boost → Chain**

---

## 1. Speed Drifters — the primary gameplay reference

**URLs:**
- Drift guide (Indonesian, itemised techniques) — https://jonooit.com/2019/07/23/panduan-drifting-boost-speed-drifters/ · **verified 2026-11-29**
- Gameplay 1 — https://www.youtube.com/watch?v=QmbCirY6GhM · *provided, video not frame-analysed*
- Gameplay 2 — https://www.youtube.com/watch?v=Yml5pvlotZQ · *provided, video not frame-analysed*

### Verified mechanics from the written guide

| Mechanic | What the guide states |
|---|---|
| **Two separate resources** | A **Nitro bar** fills by drifting; **mini boost** is earned per drift and is shorter than Nitro. Nitro is a manual button press when full |
| **Nitro decays on contact** | The Nitro bar **decreases when the car hits an object or wall** — collision is a direct resource penalty, not just a slow-down |
| **Release timing matters** | The mini-boost prompt appears *during* the drift; releasing at the wrong moment loses it |
| **Chaining is ordering** | Named techniques are literally sequences of mini boost (referred to below as **B**) and Nitro (**N**) |

### The ten named techniques

These are the "combos" the brief refers to. Paraphrased from the guide:

| Technique | Input pattern (as described) | Purpose |
|---|---|---|
| **Double Boost** | right + drift → left + drift → release when the mini-boost prompt shows → mini boost ×2 | Two boosts from one direction change |
| **WCW Boost** | right + drift → left + drift → release → **B → N → B** | Interleaves the two resources |
| **CWW Boost** | same entry → release → **N → B → B** | Nitro first, then both mini boosts |
| **Snap Boost** | 45° drift → tap direction + double-tap-and-hold drift → release while straight → mini boost ×2 | Fast direction flip |
| **Braking Drift** | right + drift → release both → hold brake → release brake at corner exit | Tightens the line |
| **Bump Boost** | drift while in contact with a wall → mini boost | Turns a wall tap into a resource gain |
| **Drift Bounce** | normal drift approaching a corner wall, too close → release both at the desired heading | Recovers a bad entry |
| **Slide Drift** | hold drift → press right and slide left → resume normal drift when the line is good | Line correction mid-drift |
| **Over Drift** | hold drift → double-tap right and hold | Deeper rotation, hairpins |
| **Quick Turn** | right + drift → release right → double-tap drift | Minimum-radius change of direction |

The guide also notes the game ships a **Training → Technique Tips** menu with a video per technique, plus per-track tips. That is a design decision worth copying: the game teaches its own combos explicitly rather than hoping players discover them.

### What this tells us about depth

- **Two resources, not one.** A short per-corner boost and a long banked boost. Our spec already has this shape (drift tiers vs the ultimate meter) but has never named it as one system. It should.
- **Ordering is the skill.** WCW and CWW earn different outcomes from the same corner. Chaining is not "boost repeatedly", it is "boost *in the right sequence*".
- **Collisions cost the banked resource.** We currently clear drift charge and break Flow. We should also drain the ultimate meter, so wall contact is a real economic loss.
- **Direction changes are the unit of combo**, not time. Every named technique contains a left→right or right→left transition.
- **A reversal is a boost opportunity.** Snap, Quick Turn and Over Drift all exploit the direction flip.

### Limitations

- The guide is a third-party Indonesian walkthrough from 2019, describing a mobile build. Numeric values are absent.
- Technique names may be community coinage, not official (the guide does not say).
- The two video links are supplied by the project owner and have not been frame-analysed here. **Someone must watch them and record timings** — see §6.

---

## 2. Supporting mechanics references

| Reference | Contribution | Category |
|---|---|---|
| **Mario Kart 8** | Three charge tiers, spark colours, drift *angle* changes charge rate, inside vs outside drift variants | [GR] |
| **Mario Kart DS** | Snaking: the degenerate straight-line charging exploit Nintendo later designed out. Our corner-factor is the direct answer | [GR] |
| **CTR Nitro-Fueled** | **Reserves**: chained boosts fill an invisible tank that holds a raised speed floor and upgrades the fire state; good/great/**perfect** release windows | [GR] |
| **SkyDrift / Infinity** | Brake-to-drift builds boost in an aerial racer; rings passed in succession multiply speed; knife-edge tilt | [GR] |
| **Burnout Crazy Drift** | Boost for holding a **sweet-spot** angle, not a max-angle | [GR] |
| **BallisticNG / Wipeout** | Airbrake-based drifting at high speed; proof that a twitchy, committed drift is sustainable in a racing game | [GR] |

---

## 3. Adaptation to aircraft

The rule from the brief: **translate the experience, do not implement car drifting.** Our foundation is the slip-angle model in the main spec — these references change presentation and tuning, never the physics.

| Speed Drifters | Sora Circuit GP | Implementation note |
|---|---|---|
| Steering input | Yaw + bank | Yaw driven by bank, not a raw axis |
| Car sliding | Slip angle | Emergent from lateral velocity decay |
| Drift charge | Boost tier charge | Sweet-spot curve × corner factor |
| Mini boost | Tier release | 1.0 / 1.6 / 2.4 s, additive thrust |
| Nitro | **Ultimate / afterburner meter** | Banked resource, manual activation |
| Double drift | Flow chain | 1.6 s window, 5 levels, speed floor |
| Snap drift | Direction-flip chain | A reversal inside the chain window |
| Braking drift | **Airbrake drift** | Reduce forward thrust while holding slip → tighter radius, faster sweet-spot entry |
| Bump boost | **Cut the corner / skim the wall** | Optional: wall *grazes* that do not exceed the collision threshold grant a small charge |
| Over drift | Deep slip | Legal, but past the sweet spot the charge curve falls |
| Quick turn | Hard-flip drift | Allowed on the second half of a gate approach |

**New mechanic surfaced by a car-only source:** *Bump Boost has no aerial equivalent in our spec.* A grazing contact that costs speed but grants charge would reward the same "hug the wall" instinct that canyon racing visually invites. Treat as **post-M1** — do not add it to the first prototype, because it competes with the sweet-spot lesson.

---

## 4. Camera behaviour per phase

The camera is the drift's narrator. Per phase:

| Phase | Camera |
|---|---|
| **Initiate** | FOV holds; slight roll begins; no snap |
| **Sustain** | Roll follows bank at ~70 % (shows the bank without disorienting); lateral offset *opposite* the slip so the drift silhouette is visible against the wall |
| **Build charge** | FOV creeps +2°, subtle speed-line density increase |
| **Release** | 90 ms FOV punch, then settle over 400 ms. **One** punch, never a zoom |
| **Boost** | Camera pulls back 1.5 m, FOV +6°, shake amplitude scaled to tier |
| **Chain** | Camera never resets between boosts — continuous roll authority is what makes a chain feel like one motion |

**Anti-pattern to avoid:** FOV oscillation on every boost. Multiple pilots in a 4-player race will chain constantly; if each boost punches the FOV, the screen strobes.

---

## 5. Visual feedback inventory

| Event | Feedback | Why |
|---|---|---|
| Charge below sweet spot | Ring inner band dim | Teaches "not enough" |
| In sweet spot | Ring aligns, wingtip sparks begin | The reward state |
| Over-rotated | Ring outer band red, sparks gutter | Teaches "too much" |
| Tier crossed | Spark colour change + audio tier step | The release cue |
| **Perfect release** | Flash + `PERFECT` | The timing payoff |
| Clean gate pass | `CLEAN` + charge tick | Precision payoff |
| Boost | Exhaust flare, ground streak, speed lines | Release |
| Flow level | **Exhaust flame colour** (Inert→Overdrive) + 5 pips | Chain state, readable from another player's screen |
| Chain window expiring | Arc drains, flame dims | Urgency |
| Wall contact | Sparks, flame dies, ring empties, meter drains | The penalty |

The exhaust flame is doing double duty as the ultimate readability system: it is visible at 300 m to opponents, it is free in the palette, and it survives pixelation where HUD does not.

---

## 6. What must still be extracted from video

This is a concrete task, not a note. Someone must watch the two supplied videos and record:

1. Frame timing from drift entry to mini-boost prompt appearing (charge duration)
2. Whether the prompt is a fixed hold time or angle-dependent
3. How long the mini boost lasts, relative to a corner
4. How the screen communicates the nitro bar draining on collision
5. Camera behaviour during WCW/CWW sequences
6. Whether direction-change chains are visually continuous or have a reset beat

Deliverable: a timing table in this file. Without it, M1 tuning starts from guesses.

---

## Licensing review needed

| Item | Status |
|---|---|
| Speed Drifters gameplay footage | Study only. Never ship, never extract assets |
| Mario Kart / CTR / SkyDrift / BallisticNG footage | Study only |
| Guide text | Paraphrased here; do not copy verbatim into shipped material |
