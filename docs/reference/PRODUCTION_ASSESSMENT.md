# PRODUCTION ASSESSMENT

Date: 2026-11-29. Scope: what to do first, what is reusable, what must be made, what is still unknown.

Three labels are used throughout: **CONFIRMED** (verified fact, see the doc cited), **ASSUMPTION** (my judgement, may be wrong), **RECOMMENDATION** (a decision proposed for approval).

---

## 1. What visual direction should be locked

**CONFIRMED by the owner's references:** PSX-style low-poly, pixel-textured, 24–32 colour palette, dithering, painted-in shading ([ENVIRONMENT_REFERENCES.md](ENVIRONMENT_REFERENCES.md) §2 for the renderer that implements this on Unity 6).

**RECOMMENDATION — lock these four, and only these four, as the style contract:**

| Locked | Value |
|---|---|
| Geometry | 200–1,500 tris for props; ≤4,000 for a hero plane; split normals, no smoothing across creases |
| Texture | 64–256 px atlases, point filtering, mipmaps off, no normal/roughness maps |
| Lighting | Unlit or vertex-lit; shading painted into textures; no bloom, SSAO, DOF |
| Palette | One global 24–32 colour set, dither for every gradient, **world colours ≠ HUD colours** |

Everything else (camera framing, prop selection, sky treatment) stays flexible until M6. Locking more than this now will conflict with the reference we have not yet been able to validate at speed.

---

## 2. Which references are strongest

| Rank | Reference | Why |
|---|---|---|
| 1 | **Lowbit PSX Desert & Canyon** | It is the environment, priced at `$3.99`, commercially licensed, in the exact format and texel density we specified |
| 2 | **VNTG Shaders** | It gives away the whole renderer we were going to write — including palette import, which was the one genuinely custom piece |
| 3 | **Speed Drifters technique list** | It converts "drift combos" from a vibe into ten itemised, nameable inputs |
| 4 | **Skydrifty** | Proves the pitch is shippable and shows the hangar/course/gate vocabulary |
| 5 | **Endfield character showcase** | The only reference that solves "3D model + 2D card + nameplate" in one composition — exactly our budget |

Weakest useful reference: **Mixkit**. Convenient, but its SFX licence is unverified and its content is video-oriented. Keep as placeholder only.

---

## 3. Which existing assets can be reused

**CONFIRMED: none.** The repository contains documentation only; the asset scan returned zero files ([ASSET_INVENTORY.md](ASSET_INVENTORY.md)).

The only "existing" material is third-party: two character screenshots for style study, which cannot ship.

---

## 4. Which assets need to be created

| Priority | Asset | Volume | Blocked by |
|---|---|---|---|
| 1 | Greybox aircraft primitive | 1 | nothing — **start here** |
| 2 | Global palette asset | 1 | owner's palette sign-off |
| 3 | Track compiler output (corridor, walls, floor, gates) | procedural | M3 |
| 4 | Prop kit | ~10 archetypes | Lowbit purchase |
| 5 | Aircraft roster | 4–6 | **owner-supplied models** |
| 6 | Pilot models + card art | 4–6 each | **owner-supplied models** |
| 7 | UI screens | 6 | palette lock |
| 8 | VFX | ~8 small effects | M1 |
| 9 | Audio | ~25 cues | source download |
| 10 | Fonts | 2 | **licence unresolved** |

---

## 5. Which assets can be prototyped with free resources

| Need | Free resource | Verdict |
|---|---|---|
| Aircraft | Sketchfab "Low Poly Plane" (CC BY 4.0) | Prototype; credit required |
| Environment props | Lowbit free 8-model sampler | Prototype → upgrade to paid pack |
| PSX rendering | VNTG (Unlicense) | Ship-quality |
| Dither/quantise fallback | DitherDown URP (Unlicense) | Ship-quality |
| Jet audio | SFXMint (CC0 1.0) | Ship-quality |
| Ambience/foley | Sonniss GDC 2026 (royalty-free) | Ship-quality |
| UI sounds | Kenney (CC0) | Ship-quality |
| Music | none cleared | **Placeholder only** |

---

## 6. Which references require licensing review

| Item | Risk | Action |
|---|---|---|
| Endfield screenshots and `endfield-ui` official images | **High.** That project states plainly it has no authorisation and its MIT licence excludes the images | Study on screen; never commit |
| Skydrifty artwork/screenshots | Medium — publisher-owned | Study only |
| Speed Drifters and kart-racer footage | Medium | Study only; paraphrase, never copy text |
| Mixkit SFX | Medium — licence unread | Read `mixkit.co/license` for the SFX item type before shipping any file |
| Fab aircraft model | Medium — licence tier selectable | Choose and archive a tier at purchase |
| Sketchfab plane | Low — CC BY 4.0 | Attribution in-game if shipped |
| Sonniss bundle | Low — but version-dated | Record licence version + download date; no pack redistribution; no AI training |
| Fonts | **Unknown** | Verify app-embedding rights per face |
| AI-generated audio and AI-assisted environment art | Low legal, medium policy | Declare in credits; conflicts if the store build claims "no generative AI" |

---

## 7. Where references are insufficient

These are the honest gaps. Each has a named owner action.

1. **How a canyon reads at 400 km/h in PSX style.** Nothing verified exists. → Produce it ourselves: M1 graybox screenshots at target speed.
2. **Speed Drifters timing values.** The written guide gives inputs, not durations, and the two videos are unanalysed. → Watch and tabulate (MOTION_REFERENCES.md §6).
3. **Aircraft and pilot model formats.** The single largest unknown in the project. → Owner answer required.
4. **UI typography.** No font identified, embedding licence unresolved. → Shortlist 3, verify licences.
5. **Music.** No cleared source. → Decide later, but budget for it.
6. **Turbo-prop / piston engine audio.** SFXMint's set is jets only. → Sonniss or record.
7. **Multiplayer feel.** No reading on what a 2–4 player drift race feels like at our speed. → Only solved by building M2.

---

## 8. What to prioritise before implementation

Ordered, and deliberately small:

1. **Buy the Lowbit pack and download the free sampler** (`$3.99`). Zero risk, immediate.
2. **Integrate VNTG into a null Unity project on 6000.3.29f1 and confirm it renders.** This is the one technical unknown that could invalidate the whole look pipeline. One afternoon.
3. **Extract and extend the palette** from the two screenshots to 24–32 swatches covering desert + character + HUD roles. Requires owner sign-off because environment hues are invented, not sampled.
4. **Answer the model-format question** (FBX / .blend / GLB / VRM).
5. **Watch the two Speed Drifters videos and fill the timing table.**
6. **Then** begin M1 — and M1 begins with a greybox, not with any asset from this pack.

---

## 9. Confirmed vs assumed — summary

**CONFIRMED**
- The repo has no assets; the Unity project does not exist yet.
- Lowbit's pack is commercially usable, `$3.99`, 139 models, GLB/FBX/OBJ, 24–648 tris.
- VNTG is public domain, Unity 6 URP, with palette import.
- SFXMint is CC0 1.0 with exactly our engine categories.
- Sonniss GDC 2026 is royalty-free for games, no attribution, no pack redistribution, licence v2.0 dated 27 Aug 2026.
- Endfield's image assets are unlicensed.
- Skydrifty exists, is mobile, is AI-rival-based, and covers our pitch.

**ASSUMED (flag these before they harden)**
- That VNTG renders correctly on 6.3 LTS — the pack targets 6.3+, so skew should be nil, but it is unverified until M0.
- **Resolved since first draft:** the editor version. 6.4 was end-of-life and outside Fusion's support matrix; the project is pinned to 6.3 LTS (see spec §4.1).
- That Lowbit's 4 m modular kit can be extended to canyon scale without looking absurd.
- That the owner's supplied models will be in a usable format and rigged.
- That a 32-colour palette can cover desert terrain, six character palettes and a five-state HUD without muddying.
- That Speed Drifters' ordering combos translate meaningfully to a two-axis flight model.

**RECOMMENDED**
- Lock the four-item style contract in §1.
- Prototype every asset need with free material first; purchase only the `$3.99` pack.
- Start implementation at M1 with a greybox regardless of what arrives from the asset side.
