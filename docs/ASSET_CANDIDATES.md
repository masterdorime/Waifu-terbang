# Asset candidates — high-fidelity menu

**Status:** the current scene uses **tevy hangar geometry** (`TevyHangarFlat.glb`,
textures stripped for glTFast compatibility), the **user-supplied MiG-35**, **Canti**
(CC-BY-4.0) as the pilot, the **user-supplied mountain_low_poly.glb**, and the
**Poly Haven Goegap HDRI** (CC0) for the sky. Captures:
`docs/mocks/canyon-menu-1080.png` and `canyon-menu-720.png`. The Innerscene F-15/hangar
remain in the project as fallbacks. The rest of this file is the shortlist/notes for the
next art pass.

## Recommended pair

| Asset | Source | Licence | Notes |
|---|---|---|---|
| **F-15 Eagle fighter jet** | https://www.innerscene.com/tools/library/3d-parts/f-15-eagle-fighter-jet-e1d11142 | **CC0 1.0** | 48k tris, 4K base/normal/metallic-roughness textures embedded, 19.46 m long, landing gear down, canopy/nozzles/cockpit split into named nodes. Standard GLB, no special extensions. Innerscene original. |
| **Aircraft Hangar** | https://www.innerscene.com/tools/library/3d-parts/aircraft-hangar-67cccf91 | **CC0 1.0** | 75 × 62 × 25 m maintenance hangar, six sliding door leaves, floodlights, office block. 8.3 MB GLB, standard JPEG/PNG materials. Same source and real-world scale as the F-15. |

The F-15 GLB was downloaded and inspected: 10 mesh nodes (`F15_Airframe`, `F15_Canopy`, `F15_Cockpit`, `F15_Engine_Faces`, `F15_Intakes`, `F15_Landing_Gear`, `F15_Nozzle_Interior`, `F15_Nozzles`, `F15_Seat`, `F15_Tires`), 10 materials, 3 embedded textures, no extensions. Good import candidate for glTFast or a Blender FBX conversion.

## Alternatives

| Asset | Source | Licence | Notes |
|---|---|---|---|
| Aircraft Hangar (LODs) | https://tevy.dev/models/aircraft-hangar | **CC0 1.0** | 43,770 tris LOD0 / 2,084 LOD2, moving doors, high-bay lamps, floor markings. GLB uses meshopt + KTX2; needs a converter or glTFast support. |
| Animated Men Pack | https://quaternius.com/packs/animatedmen.html | **CC0 1.0** | Four rigged humans with animations. Enough for thermal-orange ground crew silhouettes; no need for high-fidelity faces. |
| Concrete PBR | https://ambientcg.com/list?category=Concrete | **CC0 1.0** | Wet concrete/roughness for the apron. |
| Goegap desert HDRI | https://polyhaven.com/a/goegap | **CC0 1.0** | Bright desert opening beyond the hangar bay. |
| F-35 Lightning II | https://aizity.com/assets/free-3d-model-download/f-35-lightning-ii-fighter-jet | **CC0 1.0** | Native FBX; lower-detail fallback. Site was rate-limiting during research. |
| Low Poly Rafale Jet | https://assetstore.unity.com/packages/package/194884 | Unity Asset Store EULA | Free, includes a pilot; low-poly fallback if the realistic jet import fails. |

## Rejected

| Asset | Reason |
|---|---|
| Sketchfab F-15 / F-22 / F-16 by bohmerang | Explicitly **non-commercial** (`Can't be used in any commercial work`). Do not use. |
| Novecento Sans Wide free styles | Desktop-only licence; app embedding requires a paid licence. |
| SF Mono / SF Compact | Apple-proprietary; not licensed for this game. |
| Endfield official images | Unlicensed; study only. |

## Import decision still open

The project has no glTF importer. To use the Innerscene pair we need either:

1. add `com.unity.cloud.gltfast` to `Packages/manifest.json` (shared file; say so before changing), or
2. convert GLB → FBX in Blender (Blender is not currently installed), or
3. use the AiZity FBX / Unity Asset Store fallback, which imports natively.

The F-15 and hangar are standard GLB, so glTFast is the cleanest route.

## Character

This menu can use the owner-supplied character plate as a **layered 2D standee** over the 3D hangar/jet. That is how the current study works. A fully 3D character is still a separate asset decision: owner-supplied model, commissioned VRM/FBX, or a 2D card cropped by an artist.

Do not ship the current character crop until the owner confirms authorship/rights.
