# Main Menu - Cinematic Rendering Pass

## What was implemented

- **URP quality:** Forward+; MSAA 4; 2K main/additional shadow maps; 4 cascades;
  shadow distance 35; bias 0.04 / normal bias 0.25; SSAO tuned to 0.55 intensity,
  0.38 radius, high sample tier. Added light probes and tuned the realtime reflection probe.
- **Lighting rig:** warm practicals (3100 K), neutral character key (5400 K), cool
  fill (7600 K), cool rim (6800 K). Spot key/rim for Akari, key/fill/rim for the MiG,
  baked-style practical cookie for bay spots, broad wall/door washes, platform and floor
  bounce. Directional jet shadow removed (it produced a hard wedge); character key retains
  contact shadows.
- **PBR surfaces:** Poly Haven CC0 concrete-floor diffuse/normal on the apron and platform,
  concrete-wall normal on the back wall/door, metal-plate diffuse/normal on structural
  steel and the tevy hangar. Materials use a metallic-roughness response.
- **Environment:** local rail behind Akari, platform under her feet, floor guide dashes,
  tire-mark decal, bay stencil, maintenance cart, PBR platform seams and hazard strip.
- **Atmosphere:** depth-aware `Sora/VolumetricBeam` shader fed by generated beam noise;
  four warm god-ray shafts, a broad haze card and illuminated dust. Exponential-squared
  warm fog. A menu-only `MenuAtmospherePreset` asset controls lights, fog, god rays, dust
  and post values.
- **Post:** ACES, exposure 0.20, contrast 10, saturation 3, warm white balance, restrained
  bloom, vignette 0.18, grain 0.04, Gaussian DOF 20-56. UI remains a post-free overlay.

## Verification

- `CanyonHeatSceneBuilder.VerifyMainMenu`: passed (railing, platform, character height,
  light count).
- Captures: `docs/mocks/mainmenu-1080.png` / `-720.png`.
- Comparison: `docs/mocks/cinematic/before-1080.png` and `after-1080.png` (same camera/res).

## URP limitations / deliberate choices

- **No built-in URP froxel volumetric fog** in URP 17.3. No fake "enable a package" step
  was taken; the pass uses depth-aware beam geometry + dust + exponential fog. This is a
  volumetric *approximation*, not a froxel volume.
- **APV** is present in URP but would require a probe-volume bake. Standard light probes
  and reflection probe are used instead; no APV bake was run on this host.
- **Baked GI** was not baked (host/OOM risk); indirect fill comes from ambient trilight,
  light probes and bounce/practical lights. This is not full lightmapped GI.
- **IES profiles** were not imported; bay spots use a generated soft cookie as an
  approximation.
- **Area lights** are not a URP realtime light type; wide spots + emissive softboxes are
  used.
- **Asset Store VFX** cannot be acquired without the owner's Unity account; no account-
  locked package was added. The preset and VFX maps are local.
- The railing GLB is a thin wireframe handrail; structural rails/posts are authored around
  it so it reads at menu distance.
