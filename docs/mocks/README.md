# High-fidelity menu studies

## Main menu

- `main-menu.html` — 1920×1080 executable design study.
- `main-menu-study.png` — rendered capture.

### What is ours

The left rail, typography, hierarchy, route index, nameplate, season tag, lower third, contour motif and dither screen are original UI work built for Sora Circuit GP. They follow the editorial direction in `docs/UI_DIRECTION.md`.

### Type

- **HarmonyOS Sans** — headings, body, logo. Free for commercial use and embedding under the HarmonyOS Sans Fonts License Agreement; credit required, no modification.
- **Iosevka** — numbers, telemetry, keyboard caps, technical labels. SIL OFL 1.1.
- **Novecento Sans Wide** is not used here: its free desktop styles are not licensed for app embedding. If the owner wants the exact wide display face, we need an app-embedding licence from Synthview/Fontspring, or we keep HarmonyOS Black as the stand-in.

### What is a reference plate

`assets/hero-reference.png` is a crop of the owner-supplied image
`C:\Users\TRISTAN\Downloads\Sora Circuit GP Hangar Menu.png`.

It is used **only as the hero art plate for this composition study**. It is not a shipping asset and must be replaced by owner-supplied or commissioned character/aircraft/hangar art before release. Confirm authorship and rights before any build includes it.

The crop removes the original left menu and keeps the pilot, aircraft and hangar. The original bottom-right season card and top-right currency strip are either kept as reference or covered by the new UI; they are not production UI.

## Canyon Heat hybrid

- `canyon-heat.html` — the current target composition.
- `canyon-heat-study.png` — rendered capture.

This combines the owner's two references:

- the **sidebar / heat-ladder / race-control layout** from the Canyon Heat reference;
- the **character + normal-lit aircraft + hangar plate** from the earlier Hangar Menu reference.

There is no thermal/false-colour treatment. The jet stays normal-lit. The sidebar uses HarmonyOS Sans + Iosevka, yellow for the RACE action, red for the hot lane, tier colours for the flow pills. The character is a layered reference plate, not a final 3D character.

The production scene would replace the plate with the Innerscene hangar + F-15, a character standee or 3D pilot, and a real canyon render for the season card. The asset shortlist is in `docs/ASSET_CANDIDATES.md`.

## 3D blockout

- `mainmenu-1080.png` — the promoted `MainMenu.unity`, 1920×1080.
- `mainmenu-720.png` — the promoted `MainMenu.unity`, 1280×720 check.
- `canyon-blockout.png` — first Unity blockout of the Innerscene hangar + F-15.
- `canyon-menu-1080.png` — dev blockout capture (regenerates with the current UI).
- `canyon-menu-720.png` — 1280×720 check of the dev blockout.
- Scenes: `Game/Assets/_Project/Scenes/MainMenu.unity` (live) and
  `Game/Assets/_Project/Scenes/CanyonHeatBlockout.unity` (dev).

This is a vertical slice, not a final look pass. Current cast: tevy hangar geometry,
MiG-35, the supplied `mountain_low_poly.glb` as the hero canyon wall, a dusk sky plate,
lamp glows, light shafts and dust. The heat ladder has been removed from the main menu; the
screen is now hero + pairing + a large bottom-left RACE + a spread route index. The
top-left wordmark is the owner's PNG (recolored for the dark rail), and the bottom-right
season card uses the owner's canyon key art as its preview. The UI is uGUI, using
HarmonyOS Sans Condensed Italic and the reference's hot red. The menu camera has a
restrained ACES / vignette / grain / low-bloom grade; the UI is composited post-free so
captures match the runtime overlay.

Still placeholder: tevy KTX2 textures were stripped so its materials are flat palette
colours; the floor reflection is a one-shot probe with a pale bottom edge; dust is subtle;
workers/crates are nearly invisible; no light shafts; the season thumbnail is a block and
the reference's bottom-right season banner is missing. The next art pass is planar/wet
floor, hangar material detail, shafts, set dressing, and better season imagery.

## Game Mode Selection

- `gamemode-1080.png` — built `GameModeSelect.unity`, 1920×1080.
- `gamemode-720.png` — 1280×720 check.
- Scene: `Game/Assets/_Project/Scenes/GameModeSelect.unity`.

Four photographic cards over the owner's hangar plate. Time Trial uses the canyon key art;
Ghost/Lobby/Multiplayer use the owner-supplied Gemini images. Selected card uses the gold
frame + underline; `Esc` returns to MainMenu, `Enter` confirms. Time Trial/Ghost route to
Character Select; Lobby/Multiplayer are toasts until those screens exist.

## Pause Menu

- `pause-1080.png` — built `PauseMenu.unity`, 1920×1080.
- `pause-720.png` — 1280×720 check.
- Scene: `Game/Assets/_Project/Scenes/PauseMenu.unity`.

Huge `PAUSED` left, vertical RESUME/RESTART/CONTROLS/SETTINGS/RETURN TO LOBBY/MAIN MENU
list, `Esc BACK` / `Enter SELECT` footer. Uses the multiplayer key art as the backdrop.
The screen stops `Time.timeScale` while open; loading it additively over FlightTest is the
remaining gameplay-owner hook.

## Race Results

- `results-1080.png` — built `Results.unity`, 1920×1080.
- `results-720.png` — 1280×720 check.
- Scene: `Game/Assets/_Project/Scenes/Results.unity`.

Huge yellow `1ST` with red shadow, winning time + `NEW RECORD`, BEST LAP / AVG SPEED /
DRIFT TIME, cropped Akari portrait over the hangar plate, four-place classification panel,
`REMATCH` / `MAIN MENU`. The times and positions are placeholder race data until the sim
exposes a real result payload.

## Character Select

- `character-select-1080.png` — built `CharacterSelect.unity`, 1920×1080.
- `character-select-720.png` — 1280×720 check.
- Scene: `Game/Assets/_Project/Scenes/CharacterSelect.unity`.

Reference-style Pilot Overview on a light paper dossier: four-pilot strip across the top,
dark Akari portrait panel in the centre, flight dossier on the left (SPEED/HANDLING/DRIFT/
BOOST, best lap/wins/peak flow, four keybound mechanics), and FLOW `05`, a narrow yellow
edge stripe and light aircraft-loadout cards on the right. Focus previews the pilot; the yellow ring marks the focused
portrait; Enter commits and goes to Garage. Roster is AKARI / REN / MIRA / GHOST. Ren and
Mira use face crops from the lobby key art; Ghost uses the ghost-jet card.

## Why this exists

The first Unity pass proved the interaction shell but used procedural greybox primitives. That was a blockout, not an art direction. This study fixes the composition, type, material language and hero scale so the Unity port has a concrete visual target.
