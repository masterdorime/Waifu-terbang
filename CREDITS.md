# Credits — Sora Circuit GP

## Fonts

| Font | Files | Licence | Embedding |
|---|---|---|---|
| HarmonyOS Sans (Regular / Medium / Bold / Black) | `Game/Assets/_Project/UI/Fonts/HarmonyOS_Sans_*.ttf` | HarmonyOS Sans Fonts License Agreement | App embedding permitted; credit required; no modification |
| HarmonyOS Sans Condensed Italic (Medium / Bold / Black) | `Game/Assets/_Project/UI/Fonts/HarmonyOS_Sans_Condensed_*_Italic.ttf` | HarmonyOS Sans Fonts License Agreement | App embedding permitted; credit required; no modification. Same family as above. |
| Iosevka (Regular subset) | `Game/Assets/_Project/UI/Fonts/Iosevka-Regular-Subset.ttf` | SIL Open Font License 1.1 | App embedding permitted |

Licence texts are stored next to the fonts:

- `Game/Assets/_Project/UI/Fonts/LICENSE-HarmonyOS-Sans.txt`
- `Game/Assets/_Project/UI/Fonts/LICENSE-Iosevka.md`

**HarmonyOS Sans notice.** HarmonyOS Sans Fonts are Copyright 2021 Huawei Device Co., Ltd. and are used under the HarmonyOS Sans Fonts License Agreement. The agreement permits free commercial use and embedding, but requires this notice, prohibits modification, and prohibits redistributing the fonts as a standalone product. The font files are used unmodified.

Iosevka is by be5invis and contributors, distributed under the SIL Open Font License 1.1.

**Novecento Sans Wide is not used.** Its free styles are licensed for desktop installation only; app embedding requires a separate commercial licence from Synthview/Fontspring. The current UI uses HarmonyOS Sans Black as the display stand-in. If the owner buys the app licence, the display face can be swapped without changing layout.

**SF Mono / SF Compact are not used**; they are Apple-proprietary and not licensed for this game.

## 3D placeholders

| Asset | Source | Licence | Notes |
|---|---|---|---|
| Canti - FLCL - Low Poly Pixel Art | https://sketchfab.com/3d-models/canti-flcl-low-poly-pixel-art-2ba3ac6c2fc04541b52f2319ff071a8e | **CC-BY-4.0** | Pilot placeholder retained in the project; no longer used in the Main Menu (Akari's 3D model replaced it). Credit: “Canti - FLCL - Low Poly Pixel Art” by Obviously Dracula, licensed CC-BY-4.0. |
| tevy Aircraft Hangar | https://tevy.dev/models/aircraft-hangar | **CC0-1.0** | Geometry used. KTX2/meshopt textures were stripped for Unity/glTFast compatibility; flat palette materials are applied in-engine. |
| MiG-35 fighter jet | User-supplied `mig-35_-_fighter_jet_-_free.glb` | **Confirm before shipping** | Placeholder jet. Licence not yet recorded; confirm the original download terms before release. |
| Railing | User-supplied `C:\Users\TRISTAN\Downloads\railing.glb` | **Confirm before shipping** | Imported as `UI/Models/Railing/Railing.glb`; used as the Main Menu standing-platform railing. Materials replaced with project steel in `CanyonHeatSceneBuilder`. Confirm the original model licence/author before release. |
| Mountain low poly | User-supplied `mountain_low_poly.glb`; original https://sketchfab.com/3d-models/mountain-low-poly-71e32dedb6ae4a83b8f2ac108670f543 | **CC-BY-4.0** | “Mountain low poly” by **adventurer**, licensed CC-BY-4.0. Retained for the Canyon Heat blockout; no longer used in `MainMenu` after the enclosed hangar backdrop pass. |
| Rigged Kawaii Anime Girl Casual Style | https://www.cgtrader.com/free-3d-models/character/woman/rigged-kawaii-anime-girl-casual-style-3d-model | **CGTrader Royalty Free License (no AI)** | “Rigged Kawaii Anime Girl Casual Style 3D Model” by **KaosVS**, CGTrader. Rigged FBX used for Akari’s 3D Pilot Overview portrait and the Main Menu hangar character. Source files in `Game/Assets/_Project/UI/Models/AnimeGirl/`. Hair and outfit textures were recoloured for the Sora palette; `UI/Resources/PilotPortrait.png` is an original render sheet baked from the rigged model. |
| Female Standing Pose | Mixamo (Adobe) | **Mixamo / Adobe terms** | Animation-only pose retargeted through Akari’s Unity Humanoid avatar for the Main Menu (`FemaleStandingPose.fbx`, `MenuPilotPose.controller`). No Mixamo character mesh or textures are included. |
| Goegap HDRI | https://polyhaven.com/a/goegap | **CC0-1.0** | Sky/background lighting. Author: Greg Zaal, Poly Haven. Not used by the current menu scene (procedural dusk gradient); retained as a fallback. |
| Concrete Wall 008 | https://polyhaven.com/a/concrete_wall_008 | **CC0-1.0** | Diffuse + normal used on the Main Menu hangar back wall and bay door. Files: `HangarConcrete008.jpg`, `HangarConcrete008_Normal.jpg`; materials: `MenuHangarWall.mat`, `MenuHangarDoor.mat`. Poly Haven, CC0. |
| Concrete Floor Worn 001 | https://polyhaven.com/a/concrete_floor_worn_001 | **CC0-1.0** | Diffuse + normal used on the Main Menu apron and hero platform. Files: `FloorConcreteWorn_Diffuse.jpg`, `FloorConcreteWorn_Normal.jpg`; materials: `MenuApron.mat`, `PilotPlatform.mat`. Poly Haven, CC0. |
| Metal Plate | https://polyhaven.com/a/metal_plate | **CC0-1.0** | Diffuse + normal used for hangar steel, railing structure and catwalk. Files: `MetalPlate_Diffuse.jpg`, `MetalPlate_Normal.jpg`; material: `MenuSteel.mat`, `MenuTevySteel.mat`. Poly Haven, CC0. |
| Menu atmosphere preset and generated VFX maps | Original work for this project | — | `UI/Post/MenuAtmospherePreset.asset`; `UI/Shaders/VolumetricBeam.shader`; generated `BeamNoise.png`, `BayLightCookie.png`, `TireMarks.png`. No third-party VFX package. |
| Canyon Heat dusk gradient, mesas and set dressing | Original work for this project | — | Generated in `CanyonHeatSceneBuilder`; no external asset. |
| Hangar backdrop wall, bay door, ribs and practicals | Original work for this project | — | Procedural geometry and lights generated in `CanyonHeatSceneBuilder.ApplyHangarBackdrop`, using the CC0 Poly Haven concrete texture above. |

## Owner-supplied menu artwork

| Asset | Path | Notes |
|---|---|---|
| Sora Circuit GP logo | `Game/Assets/_Project/UI/Resources/SoraLogoLight.png` | Owner-supplied PNG. The dark wordmark was recolored to paper white for the dark UI; red, grey and geometry are unchanged. Confirm authorship/rights before release. |
| Canyon circuit key art | `Game/Assets/_Project/UI/Resources/CanyonPreview.jpg` | Owner-supplied JPEG. Used as the season-card preview and the Time Trial card. Confirm authorship/rights before release. |
| Akari standee | `Game/Assets/_Project/UI/Art/AkariStandee.png`; cropped `UI/Resources/AkariPortrait.png` | Owner-supplied character art. Used as the Results winner portrait and the 2D fallback in the Pilot Overview. The Character Select hero is now the 3D render sheet. The derivative has a cleaned alpha for the dark portrait panel. Confirm authorship/rights before release. |
| Akari 3D portrait sheet | `Game/Assets/_Project/UI/Resources/PilotPortrait.png` | Original work for this project: a 4×2 idle/blink render sheet baked from the licensed KaosVS model, with the HairAkari/ClothesAkari recolours. The source model and textures are credited above; the sheet is not a redistribution of the model pack. |
| Pilot Overview UI art | `UI/Resources/DossierPaper.png`, `PortraitAkari/Ren/Mira/Ghost.png`, `Skill*.png`, `Loadout*.png`, `JetSilhouette.png` | Original art generated for this project. Circular portraits are crops of the owner-supplied Akari/lobby/ghost images; the paper, rings, icons and jet silhouette are original. No external UI pack. |
| Game Mode cards — ghost / lobby / multiplayer | `Game/Assets/_Project/UI/Resources/GameModeGhost.jpg`, `GameModeLobby.jpg`, `GameModeMultiplayer.jpg` | Owner-supplied Gemini-generated images. Confirm authorship/rights before release. |
| Game Mode hangar background | `Game/Assets/_Project/UI/Resources/GameModeBackground.jpg` | Owner-supplied hangar image. Confirm authorship/rights before release. |

## Unity packages and generated resources

| Item | Source | Notes |
|---|---|---|
| TextMesh Pro Essential Resources | Unity `com.unity.ugui` package | Imported into `Assets/TextMesh Pro` for TMP settings, shaders and the default LiberationSans fallback |
| TextMesh Pro / uGUI | Unity package | UI framework |
| Universal Render Pipeline | Unity package | Rendering |

## Placeholder content

The pilot names, callsigns, aircraft names, stat values, ultimate names and sample classification on the Results screen are **placeholder content** authored for the menu shell. They are not final roster content and should be replaced when the owner supplies the character/aircraft bible.
