# REFERENCE_INDEX — Sora Circuit GP

**Compiled:** 2026-11-29
**Source of truth:** `docs/superpowers/specs/2026-11-29-sora-circuit-gp-design.md` + `2026-11-29-drift-and-flow-design.md`

Every entry in this pack carries a **category tag**. Nothing here is included for looking impressive.

| Tag | Meaning |
|---|---|
| **[VI]** | Visual inspiration — establishes look and feel |
| **[GR]** | Gameplay reference — demonstrates a mechanic or interaction |
| **[PA]** | Prototype asset — usable for early testing, not shipping |
| **[PC]** | Production candidate — technically and legally viable for the project |
| **[EP]** | Existing project asset — verified to exist in the repo |

**Verification status** is marked on every entry: `verified 2026-11-29` means this document's author fetched the page and read the facts quoted. `provided` means the project owner supplied the link and it has not been independently checked. No link in this pack was invented.

---

## Documents

| Document | Answers |
|---|---|
| [ENVIRONMENT_REFERENCES.md](ENVIRONMENT_REFERENCES.md) | What does the canyon look like, and what can we legally build it from? |
| [AIRCRAFT_REFERENCES.md](AIRCRAFT_REFERENCES.md) | What do the planes look like, and which models can we actually use? |
| [CHARACTER_PRESENTATION.md](CHARACTER_PRESENTATION.md) | How does a character become the identity of an aircraft? |
| [UI_REFERENCES.md](UI_REFERENCES.md) | What is the interface's visual language and information hierarchy? |
| [MOTION_REFERENCES.md](MOTION_REFERENCES.md) | What is the drift rhythm, and how does it translate to aircraft? |
| [AUDIO_REFERENCES.md](AUDIO_REFERENCES.md) | What does it sound like, and what is licensed? |
| [ASSET_INVENTORY.md](ASSET_INVENTORY.md) | What do we already own? |
| [PRODUCTION_ASSESSMENT.md](PRODUCTION_ASSESSMENT.md) | What do we do first, and what is still unknown? |

---

## The five strongest references

1. **Lowbit Lab — PSX Desert & Canyon** — `$3.99`, 139 PS1-style models, GLB/FBX/OBJ, 24–648 tris each, 256 px atlases, commercial licence. The environment gap, solved for four dollars. [Environment](ENVIRONMENT_REFERENCES.md#1-lowbit-lab--psx-desert--canyon)
2. **VNTG Shaders (Unity 6 URP)** — public domain PSX shader pack with vertex snapping, affine texture wrapping, dithering, and **custom palette import (.ase/.gpl/.hex/.pal)**. The palette-locked pipeline stops being something we write. [Environment](ENVIRONMENT_REFERENCES.md#2-vntg-shaders--the-renderer)
3. **Speed Drifters drift guide (10 named techniques)** — Double Boost, WCW/CWW ordering, Snap, Braking, Bump, Drift Bounce, Slide, Over Drift, Quick Turn. This is the combo depth the brief asked for, itemised. [Motion](MOTION_REFERENCES.md#1-speed-drifters--the-primary-gameplay-reference)
4. **Skydrifty** — a live, shipping-adjacent aerial arcade racer with a sandstone canyon, glowing race gates, and pilot+aircraft collection. The closest market comp that exists. [Environment](ENVIRONMENT_REFERENCES.md#3-skydrifty--the-market-comp) · [Aircraft](AIRCRAFT_REFERENCES.md#1-skydrifty-fleet)
5. **SFXMint jet engine set** — 11 CC0 1.0 sounds covering exactly our categories: idle, running loop, turbine spin-up, afterburner, flyby with Doppler. Zero licensing work. [Audio](AUDIO_REFERENCES.md#1-sfxmint--jet-engine-set)

---

## Reference-to-design traceability

| Design decision | Reference that justifies it |
|---|---|
| PSX low-poly + 24–32 colour palette | Owner's two character screenshots; VNTG palette import |
| Procedural corridor world | Lowbit modular 4 m grid is human-scale, not 400 km/h scale — we must generate, not tile |
| Slip-angle drift | Speed Drifters, Mario Kart 8, CTR reserves |
| Sweet-spot charge band | Burnout Crazy Drift |
| Flow chain / speed floor | CTR Nitro-Fueled reserves |
| Anti-snake corner factor | Mario Kart DS snaking postmortem |
| Gate precision bonus | SkyDrift Speed Race ring chains |
| Separate nitro bar | Speed Drifters nitro bar vs mini boost (two resources) |
| Industrial UI, not cyberpunk | Endfield design analysis (fixed grey + yellow, contour texture) |
| Broadcast information architecture | Motorsport timing/ranking conventions |

---

## What this pack does **not** contain

- No copyrighted game assets recommended for reuse. Every "[VI]" item is for study only.
- No invented polygon counts, licences, or file formats.
- No environment reference for how a canyon reads **at 400 km/h**. Nothing verified exists for that; it has to be produced by us in M1/M3.
