# PALETTE — Sora Circuit GP

**Status:** draft for owner sign-off
**Files:** `docs/art/palettes/sora-32.hex`, `sora-32.gpl`, `sora-36-full.hex`

---

## 1. What is sampled and what is invented

The character ramps are **derived** from the owner's two reference screenshots (95×95 downsample, 5-bit quantised, frequency-sorted). The desert ramps are **invented** — the references contain only a character on a flat backdrop, so there was nothing to sample. That is the part your eye needs to approve.

| Sampled (evidence) | Value | Pixel share |
|---|---|---|
| Backdrop | `#7088B0` | 75.4 % / 57.1 % |
| Signature pink-red | `#A85060` | 1.7 % / 6.2 % |
| Deep maroon | `#803838` | 0.5 % / 2.7 % |
| Shadow maroon | `#702838` | 0.3 % / 1.3 % |
| Darkest red | `#600010` | — / 0.6 % |
| Skin highlight | `#F0D0C0` | 1.4 % / 3.8 % |
| Skin mid | `#E8C0B0` | 0.1 % / 0.9 % |
| Leather mid | `#987860` | 0.7 % / 2.5 % |
| Leather dark | `#604840` | 1.5 % / — |
| Trim white | `#C8B8B8` | — / 0.4 % |

**Invented (needs sign-off):** the 6 sandstone steps, the 3 atmosphere steps, steel, and the two extremes used for outlines and specular.

---

## 2. Why 32 + 3, not 32

The brief says 24–32 colours. Two things do not belong in a *material* palette:

- **HUD** renders after quantisation (it is a UI overlay), so it can use crisp neutral values that no 3D material uses.
- **Boost signals** (cyan, amber, magenta) must be high-chroma and must sit *outside* the warm world ramp, or they stop reading as energy. They are applied additively/emissively, which is how PSX games produced glow.

So: **32 material colours, 3 emissive signal colours, plus pure white.** Everything on screen still comes from 36 values.

---

## 3. The 32

### Ramp A — Neutral / interface (6)

| # | Hex | Role |
|---|---|---|
| A1 | `#121316` | Near-black. Deepest HUD surface, outlines |
| A2 | `#23262B` | Charcoal. HUD panels |
| A3 | `#3E4348` | Mid grey. Structural lines, unlit shadow |
| A4 | `#6B7075` | Light grey. Secondary text, disabled states |
| A5 | `#A9ADA8` | Pale grey. Metal fallback, dividers |
| A6 | `#F2EEE8` | Warm white. Primary HUD text, sunlit trim |

### Ramp B — Signature red (4)

Carries the character identity into the world and the HUD.

| # | Hex | Role |
|---|---|---|
| B1 | `#500018` | Darkest red. Outlines, deep cloth shadow |
| B2 | `#702838` | Deep maroon. Cloth shadow, livery dark |
| B3 | `#983848` | Maroon. Cloth mid, livery body |
| B4 | `#C86070` | Pink-red. Hair, livery highlight |

### Ramp C — Skin (3)

| # | Hex | Role |
|---|---|---|
| C1 | `#B07868` | Skin shadow |
| C2 | `#E8C0B0` | Skin mid |
| C3 | `#F0D0C0` | Skin light |

### Ramp D — Leather and dark brown (3)

| # | Hex | Role |
|---|---|---|
| D1 | `#4A3A32` | Dark brown. Character outline, straps |
| D2 | `#604840` | Leather dark |
| D3 | `#987860` | Leather mid |

### Ramp E — Canvas, metal, trim (4)

| # | Hex | Role |
|---|---|---|
| E1 | `#D8C4A8` | Canvas / fabric light |
| E2 | `#C8B8B8` | Trim white (sampled) |
| E3 | `#8A9098` | Steel mid — airframe panels |
| E4 | `#C0C8CC` | Bright metal — leading edges, engine cowl |

### Ramp F — Sandstone strata (6)

The world. Six steps is deliberate: fewer bands and the canyon reads as a brown wall; more and it turns to mush under pixelation.

| # | Hex | Role |
|---|---|---|
| F1 | `#4A2A26` | Canyon floor dark |
| F2 | `#6E3A30` | Deep rock shadow |
| F3 | `#98503C` | Red rock |
| F4 | `#B87050` | Terracotta |
| F5 | `#D89A6C` | Sand mid |
| F6 | `#F0C090` | Sunlit sand |

### Ramp G — Atmosphere and distance (3)

| # | Hex | Role |
|---|---|---|
| G1 | `#E8D8C0` | Dust haze (fog colour) |
| G2 | `#8898B0` | Distant mesa (desaturated — the sampled backdrop hue, reused as aerial perspective) |
| G3 | `#5A6C88` | Sky zenith |

### Shared / accent (3)

| # | Hex | Role |
|---|---|---|
| S1 | `#A85060` | **Racing red.** UI danger/rival, and the character signature colour, deliberately identical so interface and character agree |
| S2 | `#F0C838` | **Signal yellow.** Reserved exclusively for "you can act now." Nothing decorative, ever |
| S3 | `#FFFFFF` | Pure white. Perfect flash core, specular hit |

Count: 6 + 4 + 3 + 3 + 4 + 6 + 3 + 3 = **32**.

### Signal / emissive (3, outside the quantiser)

| # | Hex | Role |
|---|---|---|
| X1 | `#40D8E0` | Cyan — tier 1 sparks, Flow 5 Overdrive |
| X2 | `#F0A020` | Amber — tier 2, Flow 2–3 |
| X3 | `#E048C0` | Magenta — tier 3, Flow 4 |

These are the only high-chroma colours in the game. That is why they read at 300 m.

---

## 4. Rules

1. **Nothing is generated, only selected.** Any new colour must replace an existing slot, not extend the palette.
2. **Gradient = dither between adjacent ramp steps.** Never interpolate across ramps, never blend ramp F into ramp A.
3. **Three value steps minimum between world and HUD.** A grey HUD letter over terracotta rock is unreadable; the HUD lives in ramp A where the world never goes.
4. **No pure black.** `A1` is the floor. Pure black crushes on PSX colour depth and kills dithering.
5. **Signal yellow is a verb.** If an element is not actionable right now, it is not S2.
6. **Emissive colours never appear on a diffuse material.** A cyan-painted wing is a bug.
7. **Quantise at import, not by hand.** Artists work in the palette file; the pixelator enforces it.

---

## 5. Theme swapping — the modular part

A theme is **not** a new palette. It is a replacement of **ramp F (6) + ramp G (3)** only, with everything else fixed:

| Theme | Ramp F intent | Ramp G intent |
|---|---|---|
| **Desert canyon** (v1) | Warm sandstone, 6 steps | Dust haze → cool distance |
| Alpine | Cool grey-blue rock → snow highlight | Cold haze → hard blue |
| Volcanic | Near-black basalt → ember red | Ash haze → dull orange sky |
| Ruined temple | Mossy stone → jade | Wet haze → deep green |

Nine slots, and the game reads as a different world while characters, UI, aircraft liveries and all the boost signals stay identical. That is how four courses ship without four art direction passes.

---

## 6. Validation

Before the palette is locked:

- [ ] Owner sign-off on ramp F (the invented part)
- [ ] Render a **canyon screenshot at 400 km/h** with the plane in frame — do the plane silhouette and the path ahead both read?
- [ ] Render the **HUD over the brightest sand** — does every text value clear contrast?
- [ ] Render all three boost tiers against sandstone — do cyan, amber and magenta separate from each other *and* from the rock?
- [ ] Render a pilot card against the canyon — does the character still look like themselves, or has the palette flattened them?
- [ ] Count distinct values visible in one frame. If more than ~14 are on screen at once, the scene is too busy and the palette is not the problem.

---

## 7. Import

**VNTG Shaders** accept `.ase`, `.gpl`, `.hex`, `.txt`, `.pal`, and can also build a palette from a texture. `sora-32.gpl` is the unambiguous one to use (GIMP format, labelled). `sora-32.hex` is the plain list for Lospec-style tools. `sora-36-full.hex` adds the three signal colours if a tool wants the complete set.

If a tool rejects all three, `sora-32.gpl` pasted into Aseprite and re-exported as `.ase` will work.
