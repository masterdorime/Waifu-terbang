# AIRCRAFT_REFERENCES

Scope: silhouettes, proportions, engine and exhaust presentation, wing/tail configurations, banking poses, and low-poly model candidates. Aircraft are the racing object, so their silhouettes carry the whole game's readability.

**Budget reminder from the spec:** 200–1,500 tris for props; a hero racing plane can justify 1,500–4,000 tris. Textures 64–256 px, point-filtered, palette-quantised.

---

## 1. Skydrifty fleet

**URL:** https://skydrifty.com/
**Category: [VI] visual inspiration** · verified 2026-11-29

**What it is.** Six named racing aircraft in their fleet section — Falkon (styled in the source text as "Falkon" in the fleet listing), Stormjay, Solaris, Hauler, Noctis, Orbitron — spanning "nimble prop racer" to "futuristic jet", each with Speed / Handling / Acceleration ratings and liveries.

**What to learn.**
- **Silhouette-first differentiation**: a prop racer, an airframe with a big nacelle, a delta jet and an orbit-style craft are distinguishable as black shapes. That is the bar. If two of our planes share a silhouette at 300 m, one of them is wasted.
- The fleet is presented **in the hangar, on a turntable, at a three-quarter angle, with ratings beside it**. Steal the framing, not the aircraft.
- Naming convention is adjective/noun portmanteau (Stormjay, Orbitron). Their names are trademarks — do not reuse them.

**Limitation.** Website imagery only; no models, no specs. Study only.

---

## 2. Low Poly Plane — scailman (Sketchfab)

**URL:** https://sketchfab.com/3d-models/low-poly-plane-76230052903540e9aeb46b7db35329e4
**Category: [PA] prototype asset** · verified 2026-11-29

| Fact | Value |
|---|---|
| Geometry | 1,700 triangles; 909 vertices; 809 polygons |
| Parts | "The main parts of the aircraft are separated to facilitate their configuration and animation" |
| Popularity | 5,872 downloads, 24,366 views |
| Published | Feb 2019 |
| Licence | **CC Attribution 4.0** — commercial use allowed **with credit** |
| Format | FBX mesh reported in tags; download requires sign-in |

**What makes it useful.** Separated parts (fuselage, wings, tail, prop) is exactly what our drift feedback needs — we can spin the prop, deflect ailerons, and cant the wings independently. It also tests the whole import → pixelator → Unity path in an afternoon.

**Limitations.** One generic light aircraft; not a racer's silhouette. Unknown texture set, unknown whether UVs survive quantisation cleanly. CC BY means a visible credit obligation — acceptable for a prototype, avoidable in shipping art.

**Production decision:** prototype only. Use it to prove the pipeline, not to ship.

---

## 3. Low Poly Cartoon Airplane Jet — chroma3d (Fab)

**URL:** https://www.fab.com/listings/3c8e8f6b-8daf-4987-9b79-7521fa15efc2
**Category: [PA] → possible [PC]** · verified 2026-11-29

| Fact | Value |
|---|---|
| Geometry | 3,580 verts / 3,500 faces, **quads only** |
| Texture | Hand-painted, included; UV unwrap and mapping available |
| Formats | Blender, FBX, plus converted GLB, glTF, USDZ; description also lists OBJ, DAE, STL |
| Price | ~IDR 115,461 (≈ US$7 as displayed) |
| Licence | **Selectable tier on Fab — must be chosen and recorded at purchase** |
| AI | "Allows usage with AI: Yes"; "Generated with AI: No" |

**What makes it useful.** Quad-only, hand-painted, real-world scale, centred at origin — the cleanest starting topology of the three candidates. Low enough to run through the pixelator and still look like a plane.

**Limitations.**
- Previews are Blender Cycles renders; the seller explicitly warns exchange formats "may not match the preview images exactly" and textures may need loading by hand.
- "Cartoon" stylisation is smooth-shaded and flat-coloured — the opposite of painted pixel texture. Expect a full repaint through the pixelator, not a rescale.
- 3,500 quads ≈ 7,000 tris. Over our hero budget if uncompressed; needs decimation before it belongs in a 400 km/h scene.
- Licence tier must be confirmed (personal vs professional) before it can be called a production candidate.

**Production decision:** buy one at `$7` as a **topology donor and shape reference**. Do not assume it ships.

---

## 4. Anatomy rules for our airframes

Derived from the sources above plus the readability constraint. These are the rules an artist or generator must satisfy:

| Rule | Reason |
|---|---|
| **Silhouette must resolve at 300 m in one colour** | Speed + PSX resolution destroys detail; only outline survives |
| **Readable from front, side and rear** | Rear view is what opponents see for a whole race — it is the most-viewed face in the game |
| **Wing planform is the identifier**, not the fuselage | Wings vary most in silhouette; fuselages converge to "tube" |
| **Exhaust must be a separate, emissive element** | It is the Flow-colour display (Inert→Overdrive). A plane whose flame is baked into the texture cannot communicate chain state |
| **Control surfaces separated** (aileron, elevator, rudder, prop/turbine) | Drift feedback: visible counter-deflection during slip-angle reads as "the plane is fighting the air" |
| **Banking pose must not clip the corridor** | At 55° slip, the wingtip sweep needs clearance; corridor half-width must account for wingspan |
| **Livery must survive a 32-colour palette** | No gradients, no thin pinstripes. Two flat colours + one accent, plus numeral |

**Corridor implication:** wingspan is a *gameplay* number, not just an art number. Store it per-aircraft in the `PlaneProfile` so corridor collision and wall clearance scale correctly.

---

## 5. Subject references for shape language

**Category: [VI]** — no URL needed, no licence exposure.

| Reference class | What to take |
|---|---|
| Red Bull Air Race / Reno Air Race aircraft | The *proportions* of a plane built to turn low and fast: short coupled fuselage, big control surfaces, clipped wings |
| 1930s air racers (Gee Bee, Caudron) | Extreme short-coupled silhouettes; instantly recognisable as "racing machine" rather than "aeroplane" |
| 1950s–60s jet prototypes | Intake and exhaust placement that gives a clean rear view — critical for a racing game |
| Anime mechanical design (Macross, Yukikaze) | How to make a low-poly airframe feel *authored* with 200 tris: primary mass, one strong negative space, one gesture |

**Do not** lift a specific real aircraft's livery or a specific anime design. Shape language only.

---

## Model evaluation checklist (apply to every future candidate)

Record, per model: source and creator · download availability · formats · polygon count · texture dimensions and filter setup · rigging/animation support · licence and commercial restrictions · **verdict: visual reference / prototype / production candidate**.

An attractive render is not evidence of usability. The two candidates above both look better than they will ship.
