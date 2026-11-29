# AUDIO_REFERENCES

Target: **arcade racing with an aircraft subject.** Not a military flight sim. The engine is a character with a pitch range, the drift has a voice, and the chain has a visible-audible state.

---

## 1. SFXMint — jet engine set

**URL:** https://sfxmint.com/sounds/jet-engine
**Category: [PC] production candidate** · verified 2026-11-29

**Licence (site-wide, stated on every page):** every sound is **CC0 1.0 Universal** — public domain dedication, free commercial use, **no attribution**, hotlinking welcome. Provenance is declared: "AI-generated or procedurally synthesized, then checked file by file."

**The eleven sounds, as listed:**

| File | Length | Use in our game |
|---|---|---|
| Idle Jet Engine 04 | 9 s | Menu / garage idle, countdown |
| Running Jet Engine 02 | **17.3 s, prepared loop** | Base in-race engine loop |
| Turbine Spin-Up 03 | 5.1 s | Race start, boost ignition |
| Afterburner Jet Engine 01 | 3.4 s | Ultimate / afterburner |
| Fighter Jet Flyby 01 | 3.3 s | Rival proximity pass |
| Jet Aircraft Flyby | 6 s, "natural Doppler sweep" | Rival pass-by, distance |
| Takeoff Jet Flyby 02 | 7.3 s | Start sequence |
| Reverse Thrust 05 | 5.7 s | Airbrake drift layer |
| Shutdown 07 | 6 s | Race end / results transition |
| Surging 08 | 3.2 s | Wall impact / chain break |
| Futuristic Jet Engine 06 | 9.6 s | Optional sci-fi variant for a late-tier aircraft |

**Why this is the strongest audio source we have.** It maps almost 1:1 onto the brief's category list, and it needs zero licensing work, zero credit, zero purchase. For a project on a laptop with 43 GB free, an 11-file grab is the right size.

**Limitations.**
- Loops are short (17.3 s). A continuous engine needs crossfaded looping plus pitch modulation driven by speed — plan for that in the audio implementation, not as an afterthought.
- **AI-generated provenance.** CC0 removes the legal question, but if the game ever needs a "no generative AI" declaration on a storefront, this conflicts. Record it alongside the Lowbit AI disclosure.
- These are single-engine jets. Turbo-prop and piston racers in the roster will need a different source — see §3.

---

## 2. Sonniss — GDC Game Audio Bundle

**URL:** https://gdc.sonniss.com/ · Licence: https://sonniss.com/gdc-bundle-license · Archive: https://sonniss.com/gameaudiogdc
**Category: [PC] production candidate** · verified 2026-11-29

**What it is.** A free, very large annual sound-effect giveaway from professional library vendors. GDC 2026 states **7.47 GB+, 347+ files**; the archive holds **2015–2024** (there was no 2025 bundle).

**Licence, version 2.0 (effective 27 August 2026) — verified text:**
- Worldwide, non-exclusive, **royalty-free**
- **Unlimited projects, for the lifetime of the licensee**
- Personal **and commercial** use, modification allowed, **no attribution required**
- Synchronisation with games, film, TV and interactive projects permitted
- **Restrictions:** may not resell/redistribute the sounds as a sound pack; may not use them for AI/ML training; may not claim authorship of the original recording
- The **version that governs you is the one published on the day you download** — record that date

**Use for us.** This is where the *layers* come from that a small CC0 set cannot cover: canyon wind beds, dust ambience, debris, crowd and PA material for the podium, metal impacts for wall contact, and general foley.

**Limitations.**
- 7.47 GB download against 43 GB free disk. Download, extract only what you use, delete the zips.
- Licence version discipline is real: note the download date in `CREDITS.md`.
- It is sample material, not a finished soundscape.

---

## 3. Mixkit — flying and wind

**URL:** https://mixkit.co/free-sound-effects/flying/
**Category: [PA] prototype asset** · verified 2026-11-29

46 free flying sound effects, including swooshes, pass-bys, propellers, and jet hum. Categorised under Transport → Flying with neighbours for Engine, Race Car, Airport and Wind.

**Licence status: read carefully.** Mixkit publishes a **different licence per item type** (stock video, music, sound effects, templates each have their own). The page links a "Sound Effects Free License" but the specific SFX terms were not captured in this pass. Third-party summaries state the SFX licence names video games, requires no credit, requires the licensee to be 18+, and forbids reshipping the files as a pack.

**Production decision:** acceptable for prototype and placeholder. Do **not** ship without reading `mixkit.co/license` for the SFX item type on the day of download — this is exactly the class of "free download ≠ cleared for commercial use" trap the brief warns about.

---

## 4. Kenney — UI and interface

**URL:** https://kenney.nl/assets
**Category: [PC]** · licence: **CC0**, per Kenney's own asset pages (no attribution required; the studio *logo* is not part of the grant)

Use for the short game-interaction vocabulary: select, confirm, cancel, tick, fail. One pack, not five — consistency of a click matters more than individual quality. Cheap and clean for the pass / fail / tier-cross cues.

---

## 5. Sound design mapping

Each gameplay event, its source, and its treatment. This is the spec an audio implementer works from.

### Aircraft
| Event | Source | Treatment |
|---|---|---|
| Engine idle | SFXMint Idle 04 | Loop, low-pass, quiet |
| Engine acceleration | SFXMint Running 02 | Pitch + filter driven by speed |
| High-speed loop | SFXMint Running 02 | Crossfade loop; add Sonniss wind bed at speed |
| Afterburner | SFXMint Afterburner 01 | Layered over engine with a 40 ms attack |
| **Chain state** | pitch/filter of the engine loop | Flow level raises filter cutoff and adds a harmonic layer — the flame has an audio twin |
| Turbo-prop / piston variant | *gap* | Not covered by SFXMint's jets. Source from Sonniss |

### Movement
| Event | Source | Treatment |
|---|---|---|
| Drift initiate | SFXMint Reverse Thrust 05 | Short transient, layered with wind |
| Sustained drift | Reverse Thrust 05 loop + wind | Amplitude tied to slip angle |
| **Charge buildup** | **synthesised** | A rising whine whose pitch tracks charge within the tier — the single most important audio cue in the game after the engine |
| Tier cross | Kenney tick, pitched | Step up per tier |
| Perfect release | Kenney confirm + SFXMint Turbine Spin-Up attack | One clear "click-latch" then a whoosh |
| Boost release | SFXMint Afterburner 01 | Plus a Sonniss debris/whoosh layer |
| Air rush at speed | Sonniss wind beds | Continuous, speed-mapped |

### Race
| Event | Source |
|---|---|
| Countdown | Synthesised (3 beeps + long tone) |
| Start signal | SFXMint Takeoff Flyby |
| Lap / checkpoint | Kenney, pitched, one per gate index |
| Position change | Synthesised short sweep, up for gain / flat for loss |
| Finish | Sonniss crowd + PA, layered |
| Results | Sonniss ambience bed |

### Environment
| Event | Source |
|---|---|
| Wind | Sonniss |
| Canyon ambience | Sonniss ambience beds (desert) |
| High-speed pass-by | SFXMint Jet Aircraft Flyby (Doppler) + Sonniss |

### Music
**Gap.** No verified music reference or cleared source is included in this pack. Candidates that would need licence review: Incompetech (credit-driven), Pixabay (own content licence), itch.io explicitly-licensed game-music packs. **Do not ship music without a per-track record.** Placeholder: a single loopable synth bed from Mixkit, marked as placeholder in the credits file.

---

## 6. Audio implementation notes tied to the design

1. **The charge whine is a gameplay instrument.** It must be in tune with itself across tiers (same root, stepped interval) so a player can hear "tier 2" without looking.
2. **Flow must be audible from another player's plane**, not only your own. A positional exhaust harmonic layer sells "that person is on a chain" — which is the multiplayer story.
3. **Collision is a resource loss, so it needs a resource sound**: the sonic equivalent of pressure escaping, not an impact thud.
4. **Boost never stops the engine.** Layer, don't replace. If the engine cuts for the boost, phase and momentum break.
5. **No gunfire-adjacent sounds.** One of the brief's explicit warnings: this must not sound like a military flight sim. Avoid Sonniss warfare categories entirely.

---

## Licensing review needed

| Source | Status |
|---|---|
| SFXMint | CC0 1.0 — clear. Declare AI provenance |
| Sonniss GDC bundle | Cleared for games, no attribution. Record licence version + download date; no redistribution as pack; no AI training |
| Mixkit | **Not confirmed** for SFX item type — read the SFX licence on the download date |
| Kenney | CC0 — clear |
| Music | **Unresolved.** No cleared source |
