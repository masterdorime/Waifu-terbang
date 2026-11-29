# UI_REFERENCES

Target: **a modern Grand Prix identity with Japanese industrial graphic design.** Clean, restrained, typographically confident. Not cyberpunk, not neon, not a cluttered dashboard.

---

## 1. Arknights: Endfield — the primary visual reference

**URLs:**
- Game interface analysis — https://icaruszezen.github.io/endfield-ui/design/game/
- Design-system index — https://icaruszezen.github.io/endfield-ui/design/
- Character showcase — https://playcraft.space/gallery/arknights-endfield/si-max-potential-showcase/
- Combat HUD — https://playcraft.space/gallery/arknights-endfield/arena-games-combat-party/
- Profile theme — https://playcraft.space/gallery/arknights-endfield/profile-theme-showcase-aspiration/

**Category: [VI]** · all verified 2026-11-29

### Verified facts about the language

The `endfield-ui` project is an unofficial design-spec reconstruction of the game's interface. Its own documentation is unusually explicit about the system, and three findings are directly usable:

1. **The in-game interface is a fixed grey + yellow palette that does not follow light/dark themes.** Only item cards have separate light and dark backgrounds. In other words: the UI is a *material*, not a theme. Adopt this — our HUD should not invert with a settings toggle; it should be one consistent instrument.
2. **Contour-line texture** is used as the recurring decorative motif on circular icon buttons. A topographic line pattern is a natural fit for us (canyon, flight path, elevation) and is cheap to draw.
3. **Halftone and diagonal-stripe decoration** appear on confirmation panels — printed, industrial, mechanical. This is the "graphic design" half of the brief, and it costs one texture.

The gallery entries add the compositional layer: `character-presenter`, `character-preview`, `nameplate`, `portrait-panel` patterns, with a small palette readout per screen.

### The most transferable single idea

**Restraint as hierarchy.** Endfield screens carry a lot of information but each screen has exactly one large element and one small dense block. The dark surfaces are large and quiet; the yellow appears only where the player must act. That discipline is what makes it read as industrial rather than cluttered.

### Limitations

- `endfield-ui` is an unofficial fan project. It publishes **30 official images** and explicitly states they are **not licensed**, that its MIT licence covers only code, and that the images may be pulled on request. **Do not copy any Endfield image into our repo or build.**
- The design analysis is written in Chinese; the concepts translate, the wording is not quotable.
- Endfield is cel-shaded anime over 3D. Our game is PSX low-poly. Copying composition is legitimate; copying *rendering* assumptions is not.

---

## 2. Grand Prix broadcast graphics — information architecture

**Category: [GR] gameplay/IA reference.** Motorsport broadcast convention, not a specific product. No URL required; the conventions below are the reference.

Broadcast graphics solved our exact problem decades ago: **show the minimum needed to understand a race at a glance, at speed, while the subject is moving.**

Adopt directly:

| Convention | Our use |
|---|---|
| Position tower, fixed on the left, ordered by classification | 2–4 player race order, with gap to leader, not absolute time |
| Sector / split indicators (purple = personal best, green = better) | Per-gate sector deltas; ideal for validating a drift line |
| Lap counter + lap time + best, in a fixed block | Top-right |
| Onboard telemetry bar (throttle/brake traces) | **Our charge ring and Flow arc are the equivalent** — one continuous instrument, not three widgets |
| Driver name + number card, lower third | Nameplate for the player's character |
| Countdown lights, then a green state | Start sequence; keep the light-bar, it is universally read |
| Results with gap column and fastest lap | Podium screen |

**What not to bring across:** broadcast's tiny uppercase annotation text. At 400 km/h on a 1080p screen it will be unreadable. Our minimum HUD type size should be set by an on-screen angular-size test, not by broadcast convention.

---

## 3. Palette reconciliation

The brief proposes: warm white, charcoal, black, neutral grey, restrained racing red, signal yellow.

The reference screenshots of the owner's character art yield: `#7088B0` (backdrop blue-grey), `#A85060` (signature pink-red), `#803838`, `#702838`, `#600010`, `#F0D0C0` / `#E8C0B0` (skin), `#987860` / `#604840` (leather), `#C8B8B8` (trim white).

These reconcile cleanly if we assign roles:

| Role | Value | Note |
|---|---|---|
| UI base / surfaces | Charcoal `#1D1F22` … warm white `#F2EEE8` | Two values, no gradient |
| Structural line | Neutral grey | 1 px, palette-quantised |
| Player / active signal | **Signal yellow** | Reserved exclusively for "you can act now" |
| Rival / danger / warning | **Racing red** ≈ `#A85060` | Ties UI to the character palette rather than inventing a new red |
| World characters | Maroon ramp from the screenshots | The warm ramp belongs to the *world*, not the HUD |

**Rule that prevents the classic failure:** the HUD never uses the canyon's own colours. Sand, terracotta and dust belong to the world; the interface is charcoal, white, grey, one red, one yellow. That single separation is what stops the HUD from disappearing into the background.

---

## 4. Required screens — hierarchy

"First / second / third" is what the eye must hit, in order, within about one second.

### 4.1 Main menu
- **First:** the game's name and a single unambiguous action (*Race*).
- **Second:** the player's current character/plane pairing, as a large composed image.
- **Third:** secondary routes (Garage, Options, Quit), small, one corner.

Reference logic: Endfield's splash/entry screens put one mark and one verb against a large quiet field.

### 4.2 Character select
- **First:** the selected character at full height, aircraft behind/beside them.
- **Second:** the roster strip, horizontal, small portraits, current selection unmistakable.
- **Third:** three stats + drift profile line + ultimate name.

Reference: Endfield "Max Potential Showcase" (model in a place, portrait + nameplate in a corner); Skydrifty carousel.

### 4.3 Garage
- **First:** the aircraft, three-quarter view, lit, slowly rotating.
- **Second:** the pilot at the nose — the pair is the point.
- **Third:** livery swatches and drift-profile chips along one edge.

Reference: Skydrifty hangar framing; Endfield model-in-environment.

### 4.4 Versus / lobby
- **First:** the two-to-four pairings, opposed, as a horizontal band.
- **Second:** room code and player slots, plus ready state.
- **Third:** the course name and a one-line description ("tight turns, brave moves").

Reference: fighting-game versus framing (universally legible) + broadcast lower-third conventions.

### 4.5 Race HUD
- **First:** the charge ring/sweet-spot band at the reticle, and the Flow arc. These are the game.
- **Second:** position, lap, gap — top-left/top-right blocks, quiet.
- **Third:** speed, boost timer, ultimate meter, all peripheral.

The single most important UI decision in the whole game: **the drift instrument must be readable while the player is looking at the corner, not at the HUD.** That means the charge state lives near the crosshair and in the wingtip spark colour, not in a bar in a corner.

### 4.6 Results
- **First:** finishing order with the winner's plane and pilot composed as the podium image.
- **Second:** the gap column.
- **Third:** per-player best lap and peak Flow level.

---

## 5. Type and motion rules

| Rule | Value |
|---|---|
| Type families | One grotesque for numerals/labels, one condensed for headings. Pixel-friendly, no thin weights |
| Numerals | Tabular, always. Timing that jitters is unreadable |
| Corner radius | 0 or 2 px. Rounded cards are explicitly out per the brief's "avoid" list |
| Motion | 80–120 ms state changes; no bounce; no parallax in the HUD |
| Dither | 2×2 ordered on any HUD gradient — must match the world's dither so the UI belongs to the same renderer |

---

## Licensing review needed

| Item | Status |
|---|---|
| Endfield screenshots (gallery + `endfield-ui` assets) | **Unlicensed.** Study only. Do not commit |
| Typefaces | Must be checked per face for game embedding; many "free" fonts exclude app embedding |
| Broadcast graphics | Convention only, no asset taken |
