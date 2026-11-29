# ENVIRONMENT_REFERENCES

Scope: the desert canyon, its track-side geology, distant scenery, surface treatment, landmarks, and how the world communicates speed. Rendering constraints are covered here too, because "PSX look" is a renderer decision before it is a model decision.

---

## 1. Lowbit Lab — PSX Desert & Canyon

**URL:** https://lowbitlab.itch.io/psx-desert-canyon
**Category: [PC] production candidate** (environment props) · verified 2026-11-29
**Free sampler:** https://lowbitlab.itch.io/free-psx-desert-canyon-sampler

**What it is.** 139 PS1-style models in 9 categories, built to "build a sun-baked canyon road in an afternoon."

| Fact | Value |
|---|---|
| Price | `$3.99` (50 % off `$7.99` as of 2026-11-29) |
| Contents | 139 models; 2 × 256 px atlases (props on 32 px tiles, terrain on 64 px tiles); 3 panorama sky strips |
| Formats | GLB, FBX, OBJ + MTL per model, plus one `.blend` with everything laid out |
| Geometry | 24–648 triangles per model, 29,512 total; metres; origin at base |
| Grid | Modular 4 m; terrain, canyon, road and adobe pieces snap without offsets |
| Extras | Godot 4 demo scene with 3 moods; Unity/Unreal import notes |
| Unity note | Set texture filtering to **Nearest** |
| Licence | Commercial **and** non-commercial, royalty-free, unlimited projects; modify allowed; **no credit required**; **no resale or redistribution of raw models, textures or `.blend`** |
| AI disclosure | itch.io tags it "AI Assisted" with Code and Text disclosures |

**What to learn from it.**
- The pack is a *reference implementation of a taste*. Look at how a 32 px prop tile and a 64 px terrain tile survive being magnified — that is our texture budget, exactly.
- Its modular kit proves the value of a shared grid and texel density. Our procedural corridor should emit geometry that sits on the same 4 m module so hand-placed props drop in without rescaling.
- Baked vertex-light shading + warm dust fog is the exact look we specified: shading painted in, not computed.

**Limitations — and one that matters a lot.**
- **The kit is human-scale.** Canyon walls are modular 4 m segments designed for a car on a road, 3–15 m tall. Our corridor needs walls 60–200 m tall so a plane at 400 km/h is *inside* a canyon rather than skimming a garden wall. **This pack is a detail layer, not the canyon.** Use it for foreground rubble, arches, ruins at ground level, and the modular wall band at the corridor floor; the mega-geometry comes from our sweep generator.
- Theming is "road-trip horror / western wasteland" — cacti, gas stations, mine rails, car wrecks. We keep the rock, sand, adobe and mesa; we drop or selectively use the Americana.
- AI-assisted disclosure is declared. Record it in the credits file; if the project later declares "no generative AI", this pack conflicts.

**Production decision:** buy it (`$3.99`), start from the free 8-model sampler this week, and treat it as the **prop library**, not the terrain.

---

## 2. VNTG Shaders — the renderer

**URL:** https://colby-o.itch.io/vntg-shaders · https://github.com/Colby-O2/VNTG
**Category: [PC] production candidate** (rendering) · verified 2026-11-29

**What it is.** A PSX-inspired shader pack plus CRT post-processing for **Unity 6 URP**, built across multiple game jams.

| Capability | Why it matters to us |
|---|---|
| **Custom palette import** — `.ase`, `.gpl`, `.hex`, `.txt`, `.pal`, or from a texture | Our 24–32 colour global palette becomes a drop-in asset instead of a custom shader |
| 9 dither patterns, additive and multiplicative, pixel-perfect or custom scale | The dithering layer of the style spec, already parameterised |
| Vertex snapping with customisable resolution | PSX geometry wobble, with the option to disable at speed |
| Affine texture wrapping | The perspective-incorrect UV swim that defines the era |
| Reduced colour depth, texture downsampling, texture-space dithering | The "crunchy" half of the reference screenshots |
| Four lighting models incl. Unlit and **Vertex Lit** | Matches "shading is painted, not computed" |
| **Flat gradient skybox that follows camera pitch and roll** | Solves our horizon for free in a canyon |
| Stylised fog | Distance haze without volumetrics |
| Full-screen pixelation + colour depth | The low-res render-target look as a renderer feature |

**Compatibility:** Unity 6+ (6000.x), URP, **Render Graph supported**, desktop and WebGL.

**Licence:** shader code **Unlicense** (public domain); example assets **CC0 1.0**. Commercial use, modification and redistribution permitted, no credit required.

**Limitations / risk.**
- Distributed as `.unitypackage` built for Unity **6.2** and **6.3+**; our editor is **6000.3.29f1 (6.3 LTS)**, so we use the 6.3+ package and skew is minimal. Its README claims Render Graph support, which 6.4+ requires (6.4 removed URP Compatibility Mode entirely). **Still verify in M0 before committing to it** — this pack is holding up the entire look pipeline.
- It is a shader pack, not an art direction. It will make anything look PSX; it will not make anything look *good*.

**Production decision:** integrate in M0, ahead of any modelling. If it fails on 6.3 LTS, fall back to `RTWarner/DitherDown-URP` (public-domain dithering + quantisation for Unity 6, with documented nearest-neighbour render-scale setup) plus a hand-rolled vertex-snap shader.

**Alternatives checked (in order of preference):**

| Pack | Licence | Note |
|---|---|---|
| `Kodrin/URP-PSX` — https://github.com/Kodrin/URP-PSX | MIT | Older, pre-Render-Graph, Shader Graph subgraphs. Useful as reading material |
| `RTWarner/DitherDown-URP` — https://rtwarner.itch.io/ditherdown-urp | Unlicense | Dithering + quantisation only; pairs with URP render scale 0.333 and Nearest-Neighbour upscale |
| `useclip/PSX Retro Shader` — https://useclip.itch.io/psx-retro-shader-for-unity-urp-unity-6-65-ready | Name-your-price | Unity 6/6.5, Bayer 4×4, affine mapping, Forward+ |
| `Andrea Dahnberg/Retro Master Shader` — https://andicraft.itch.io/retro-master-shader | **CC BY 4.0** | Excellent per-texel lighting; requires visible credit |
| `sourpickle35/True PSX Effects` — https://sourpickle35.itch.io/true-psx-shader-unity-urp | Paid `$19.99` | Hardware-accurate (psx-spx derived): 5-bit colour, real 4×4 matrix, linear-in-1/z fog. Requires Unity 6000.5+ |

---

## 3. Skydrifty — the market comp

**URL:** https://skydrifty.com/
**Category: [VI] + [GR]** · verified 2026-11-29

**What it is.** A mobile arcade *airplane racer* built on exactly this pitch: planes, canyon, gates, pilots.

| Fact | Value |
|---|---|
| Status | iOS "in development / awaiting App Store review"; Android waitlist |
| Racers | 8 on the line |
| Content | 4 worlds, 20 routes, 14 aircraft, 2 laps per race |
| Modes | Circuits vs 7 AI rivals; single-lap EXTREME runs; shortcuts, items, stunts |
| Progression | Pilots, aircraft, paints collection |
| Environment | "Sunbreak" world — sandstone cliffs, turquoise water, **Day or Golden Hour** lighting |
| Courses | Sunbreak Loop (easy, wide skies) / Ridge (medium, altitude) / Canyon (hard, tight turns) |
| Gates | "Glowing race gate" — visible in course screenshots |

**What to learn.**
- **Course difficulty is expressed as spatial generosity, not as a speed number**: wide skies → altitude → tight turns. Adopt that vocabulary when authoring our spline.
- **Golden Hour vs Day** as a shipping variant of one course is cheap content: same geometry, different sun angle, fog colour and palette bias. Directly reusable in our theme layer.
- Gate visual treatment: glowing frames read at speed where textured geometry does not.
- Their hangar presents **Speed / Handling / Acceleration** as three base ratings. That is our three-stat model, validated.
- Our differentiation is real and defensible: they are mobile, AI-only, item-based; we are PC, 2–4 player online, drift-chain-based, PSX-rendered.

**Limitations.** Not playable on PC yet, so no hands-on feel study. Website screenshots and trailer only. **Do not** copy their art, names, or course layouts.

---

## 4. Real geology as shape targets

**Category: [VI]** — subject reference, no licence needed, no URL required.

Our canyon does not need to be a real place, but its *shapes* should be geologically plausible, because plausible shapes are what make low-poly read as "canyon" instead of "brown corridor":

| Feature | Where to look | Use in the generator |
|---|---|---|
| Slot canyon: tall, narrow, sinuous, light bouncing between walls | Antelope Canyon (Arizona) | The signature corridor profile — narrow at the floor, overhanging at the top |
| Sheer stratified walls with horizontal banding | Grand Canyon, Zion | Wall texture banding; our 64 px terrain tile should band, not speckle |
| Isolated buttes and mesas on a plain | Monument Valley | Distant silhouette ring |
| Incised meander | Horseshoe Bend | Natural explanation for 180° corners in the spline |
| Natural arch | Delicate Arch, Double O | Landmark objects every ~800 m |
| Hoodoo / balanced rock | Bryce Canyon | Vertical punctuation props at corner apexes |

**Production decision:** encode these six features as generator parameters and prop-scatter rules, not as an artist's memory.

---

## 5. How scenery communicates speed (design rules, not references)

At ~400 km/h a reference object passes in under a second. What survives is **repetition and scale**, not detail:

1. **Foreground chunky elements at close range.** Wall fragments, boulders and arches passing within 30 m do more for speed than any distant vista.
2. **A layered parallax stack.** Near wall → mid ridge → far mesa ring → sky. Four layers, each with a different fog value. This is the SkyDrift/"mesas in the haze" trick and it costs almost nothing.
3. **Alternating light and shadow bands** from canyon overhangs. High-frequency luminance change is the strongest cheap speed cue.
4. **A continuous ground reference.** Because we have no road, add a *floor* — sand ribbon, dry riverbed, or shadowed canyon floor — that always reads under the plane. Without it, altitude is unreadable and speed feel collapses.
5. **Gate cadence as a metronome.** Gates every N seconds give the eye a rhythm; spacing them evenly at constant time intervals (not constant distance) keeps perceived speed constant.

**Gap flagged:** nothing verified in this pack demonstrates a PSX canyon *read at 400 km/h*. Rule 5 and rule 2 are hypotheses. They must be validated with screenshots from the M1 graybox at target speed — not in M6.

---

## 6. Corridor scale sheet

The Lowbit kit is human-scale and **must not be scaled up** — stretching a 4 m module to 40 m destroys its texel density and turns 32 px tiles into blur. So the canyon is built in three tiers with three different sources.

| Tier | Height | Source | Texel density |
|---|---|---|---|
| **1 — Floor band** | 0–15 m | Lowbit modules at **1:1** (rock, adobe, sand, arches, rubble) | Unchanged |
| **2 — Mid-wall** | 15–80 m | **Generated sweep**, banded strata texture | Fixed, tiled by world distance |
| **3 — Rim + backdrop** | 80–220 m + distant ring | Generated silhouette, flat ramp colours, no texture detail | None — colour only |

**Dimensions at ~400 km/h (111 m/s):**

| Feature | Value | Why |
|---|---|---|
| Corridor width — sweep | 140–260 m | Room for a full chain without touching a wall |
| Corridor width — technical | 90–140 m | Forces commitment; still clears an 11 m wingspan at 55° slip |
| Corner radius — full speed | 300–600 m | Roughly 2–4 g arcade lateral load |
| Corner radius — technical | 120–250 m | Requires airbrake or a slower entry |
| Wall height | 60–180 m | Encloses the plane; a 15 m wall reads as a curb |
| Gate opening | 45–70 m wide, 30–45 m tall | Must subtend enough screen angle at 111 m/s to be read |
| Gate spacing | 300–600 m (~3–6 s) | Even **time**, not distance, keeps perceived speed constant |
| Landmark height | 150–400 m | Arch, monolith, mesa — one per ~800 m |
| Floor ribbon | 60–120 m wide | Without a visible floor, altitude and speed are unreadable |
| Fog start / full | 1.2–1.8 km / 4–5 km | Keeps tier 3 soft without hiding a gate |
| Distant ring | 3–6 km | Parallax only; never approachable |

**Strata band height: 8–20 m.** At 111 m/s a band passes the camera every 0.07–0.18 s. That frequency is the cheapest speed cue in the entire project and it must be tuned as a *time* value, not a texture value.

**Texel rule:** every surface holds a fixed texels-per-metre figure across all three tiers. Tier 1 gets 32 px tiles at 1:1, tier 2 tiles its band texture by world distance, tier 3 has no texture at all. This is why the world can be 180 m tall without looking like four different games stacked.

---

## Licensing review needed

| Item | Status |
|---|---|
| Lowbit pack | Commercial use permitted, no credit, no redistribution of raw assets. Keep purchase receipt. Declare AI-assisted origin |
| VNTG | Unlicense / CC0. No obligation |
| Skydrifty screenshots | Valve/Hypergryph-type risk: **study only**, never ship |
| Real-location photography | If any is ever sourced for texture derivation, verify per-image licence |
