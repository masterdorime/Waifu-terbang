# UI Direction — Sora Circuit GP

**Status:** direction change approved by owner (2026-12-02)

## The split

| Layer | Direction |
|---|---|
| Gameplay environment / map | PSX low-poly, dither, 32-colour world palette |
| Menus, HUD, overlays | High-fidelity editorial UI; not PSX-constrained |
| Menu showroom (hangar / podium) | High-fidelity hero presentation |

This is deliberate. The world can be rugged and low-poly; the racing organisation's interface should feel premium, printed and intentional. The menu is a showroom, not the cockpit.

The race HUD remains uGUI + TextMeshPro and keeps its neutral ramp + signal-yellow language. Menus can use the full editorial system. The 32-colour palette is the **world** palette; the UI uses a small, controlled editorial set drawn from the same family:

| Role | Value | Use |
|---|---|---|
| Ink | `#121316` | Deep UI field, rails |
| Charcoal | `#23262B` | Panels, secondary field |
| Steel | `#3E4348` | Structural lines |
| Grey | `#6B7075` | Secondary labels |
| Pale | `#A9ADA8` | Tertiary text |
| Paper | `#F2EEE8` | Primary text |
| Signal yellow | `#F0C838` | The action: focus, primary CTA, active state |
| Racing red | `#A85060` | Character identity, rival/danger, section rules |
| Signal red | `#D1394F` | Measured from the Canyon Heat reference; logo plate, hot-lane arrow, FL5, section accents |
| Deep red | `#8E2231` | Red shadow/plate under the signal red; never body text |
| Distant blue | `#8898B0` | Aerial perspective / rare cool accent |

No new hues beyond this set without recording them as UI tokens.

## What we are taking from Arknights: Endfield

The repo research is in `docs/reference/UI_REFERENCES.md`. The principles we are applying:

1. **A fixed grey + yellow UI.** The interface is a material, not a theme toggle. Menus do not invert.
2. **Restraint as hierarchy.** One large element and one small dense block per screen. Large quiet dark fields. Yellow only where the player must act.
3. **Printed-industrial material language.** 1px rules, contour lines, halftone/dither, diagonal-stripe details, corner brackets, micro annotations. Not glass cards, not bloom.
4. **Model in a place.** The pilot and aircraft are composed in the hangar, not floating on a gradient. Nameplate and data anchor to a corner.
5. **Typographic confidence.** Big display type, wide-tracked micro labels, tabular numerals, generous spacing. Type does the work before decoration.
6. **One accent with a job.** Yellow = action. Red = identity/rival. Do not use red as the focus state.

We do **not** use Endfield's official images or copy composition pixel-for-pixel. The `endfield-ui` project explicitly states its official images are unlicensed. Principles only.

## Component kit

| Component | Rule |
|---|---|
| Primary action | Huge condensed label, yellow marker/underline, one per screen. `RACE` on the main menu. |
| Route row | Small number, condensed label, 1px rule, yellow only on hover/focus. |
| Nameplate | Corner-anchored; pilot name, callsign, aircraft, stats, livery swatches. Red top rule. |
| Stat block | 5-block pips; no yellow unless the stat is the active comparison. |
| Roster card | Number, name, aircraft, three swatches; selected state uses a yellow rule, not a card fill. |
| Season tag | Red label, paper text, oversized ghost numeral; never yellow. |
| Lower third | Flat ink bar, thin top rule, keyboard hints and build id; no rounded card. |
| Data row | Position / pilot / gap / best lap / flow; tabular numerals; 1px separators. |

## Type

The stack now mirrors the actual Endfield type roles, with licence-safe choices:

| Role | Face | Licence |
|---|---|---|
| Display / headings / body / logo | **HarmonyOS Sans** (Regular, Medium, Bold, Black) | HarmonyOS Sans Fonts License Agreement: free commercial use and embedding, **must credit**, **no modification** |
| Editorial display / labels | **HarmonyOS Sans Condensed Italic** (Medium, Bold, Black) | Same HarmonyOS licence. The condensed italic is the Endfield-style voice for SORA, RACE, names and tracked labels. |
| Numbers, telemetry, IDs, micro labels | **Iosevka** (Regular) | SIL Open Font License 1.1 |
| Optional wide display | **Novecento Sans Wide** | **Not free for app embedding** — the free desktop styles are desktop-only. Buy an app licence or use HarmonyOS Black as the stand-in |

- Use HarmonyOS Sans for essentially all interface text; it has proportional and tabular figures.
- Use Iosevka only where a technical, fixed-width voice helps: split times, gap columns, IDs, telemetry, keyboard caps.
- Micro labels: 9–11px, tracking 0.24–0.42em.
- No thin weights, no script faces, no decorative serif.
- **Do not use SF Mono / SF Compact** (Apple proprietary) or unlicensed Novecento files in a build.
- The HarmonyOS licence requires a prominent notice in the software; keep it in `CREDITS.md` and an in-game credits view.

## Motion

- State changes: 90–120 ms, ease-out; no bounce.
- Focus: marker/underline scale + label lift; no glow.
- Screen transition: 100 ms ink fade.
- No parallax inside the HUD. Menu hero may have a very slow camera drift (≤0.2 Hz).

**Menu showroom grade exception.** The PSX world and the race HUD stay ungraded and unbloomed. The menu hero camera may use a restrained grade: ACES tonemapping, low contrast/saturation trim, vignette, film grain and ≤0.12 bloom. The UI is Screen Space Overlay, so the grade must never touch the interface; the capture tool composites the graded scene and the post-free UI separately.

## Implementation

| Surface | Stack |
|---|---|
| Menus (main, select, garage, results, settings) | UI Toolkit: UXML + USS + thin C# controller |
| Race HUD | uGUI + TextMeshPro |
| Menu hero | 3D scene (real hangar + models) or composited hero plate; separate from UI layer |

The menu shell logic (roster, session, focus/input) is already in `Game/Assets/_Project/Scripts/UI`. The next pass should move layout to UXML/USS while keeping the data model.

## Asset plan

| Asset | Source | Status |
|---|---|---|
| Hangar environment | tevy `Aircraft Hangar` (CC0 1.0), or Innerscene (CC0) | Candidate; import path needs glTFast or conversion |
| Character / pilot | Owner-supplied or commissioned illustration/model | **Blocking** |
| Aircraft | Owner-supplied or commissioned model/illustration | **Blocking** |
| UI textures | Original contour/halftone/dither textures generated in-project | To build |
| Fonts | Barlow / Barlow Condensed (SIL OFL 1.1) | In repo |

## Definition of done for the high-fidelity pass

- [ ] Main menu matches the editorial hierarchy: one hero, one primary action, one quiet index.
- [ ] No generic live-service clutter (currency/mail) unless the game actually has that meta.
- [ ] Yellow appears only on actionable/selected elements.
- [ ] Every screen works at 1920×1080 and 1280×720.
- [ ] Hero art is owner-cleared; no Endfield or other unlicensed reference asset ships.
- [ ] UI is navigable with keyboard and gamepad, with a visible focus state.
- [ ] No per-frame string allocation in HUD/menu code.
