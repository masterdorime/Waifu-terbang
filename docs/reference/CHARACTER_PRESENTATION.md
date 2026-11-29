# CHARACTER_PRESENTATION

Scope: how a character becomes the identity of an aircraft, across selection, pairing, garage, profile and podium. Characters are **not** cockpit occupants — they never appear in-race.

**Hard constraint:** the owner supplies the pilot 3D models. This document therefore specifies *presentation*, not character design. No copyrighted character design may be reused as production art.

---

## 1. Arknights: Endfield — character showcase

**URL:** https://playcraft.space/gallery/arknights-endfield/si-max-potential-showcase/
**Category: [VI] visual inspiration** · verified 2026-11-29

**What the screen actually contains** (as catalogued by the gallery):
- A **full-body 3D model** of the operator standing in the world (a forest path), not floating on a background plate
- A **2D illustrated portrait** in the bottom-left with a black **nameplate** and a "Max Potential Showcase" tag
- A small publisher tag beneath the nameplate
- Patterns catalogued as `character-presenter`, `character-preview`, `nameplate`, `portrait-panel`
- Screen palette dominated by dark greens (`#414b33`, `#293b34`, `#1d2623`) — the palette follows the *scene*, not a fixed brand ramp

**What to learn.**
1. **Two representations at once.** A 3D model for presence and a 2D portrait for detail. This is the key trick: the player gets a "real" figure to believe in and a crisp illustration to *like*, at a fraction of one high-fidelity asset.
2. **The nameplate anchors a corner**, not a centre. The character owns the frame; the information is a placard.
3. **Model stands in a place.** The environment behind the character does identity work — it says where this person is from. Translate directly: our pilot stands on the canyon rim, in the hangar bay, or beside their aircraft, never on a void.

This is our strongest single composition reference, and it maps 1:1 onto "3D pilot model + 2D illustrated card", which is precisely what the spec committed to.

**Limitation.** Screenshot study only. The gallery is an unofficial fan project and states it is not affiliated with GRYPHLINE. Do not copy composition pixel-for-pixel, and do not reuse any artwork.

---

## 2. Endfield — profile presentation

**URL:** https://playcraft.space/gallery/arknights-endfield/profile-theme-showcase-aspiration/
**Category: [VI]** · listed in the same verified gallery, screenshot page not individually opened

**What to learn.** Profile screens are where the character stops being a stat block: a themed background, a large portrait, and a small dense block of text and numbers. The information is deliberately *subordinate* to the portrait. For our profile panel, the drift profile should be presented as a readable personality ("charges slowly, chains forever") rather than as a table of floats.

**Limitation.** Same as above; study only.

---

## 3. Skydrifty — pilot artwork

**URL:** https://skydrifty.com/
**Category: [VI]** · verified 2026-11-29

**What it is.** 14 pilots shown as painted character artwork paired with aircraft, plus aircraft liveries and a hangar collection loop.

**What to learn.**
- **Pilot and aircraft are presented as a pair.** "YOUR PLANE. YOUR PILOT." — the roster is a grid of *combinations*, not two separate lists. This is the strongest structural idea available to us: it makes the plane feel like an outfit the character wears.
- Pilot artwork is **flat, graphic, high-contrast** — it survives being small in a carousel.

**Limitation.** Mobile-only, not hands-on inspectable. Study only.

---

## 4. Character-as-aircraft-identity: the mapping

The brief's requirement is that the character feels like the identity of the aircraft, not a pilot standing next to a generic plane. Concrete devices that achieve this:

| Device | Implementation | Cost |
|---|---|---|
| **Livery derives from the character's palette** | Take 3 swatches from the pilot's colour set, assign to fuselage / wing / accent | Free |
| **A personal mark on the airframe** | A squadron numeral or emblem from the character's motif, on the tail | One texture |
| **Exhaust colour is the character's signature** | Flow states tint toward the character's hue | Free (shader parameter) |
| **The pilot appears in the hangar standing against their plane's nose**, not beside a podium | Reuses the Endfield "model in a place" device | Free |
| **Podium = plane behind, pilot in front, nameplate in the corner** | Single composition reused at every result | Free |
| **Card art uses the pilot's palette plus one strong graphic element** | Ties the 2D card to the 3D world | One illustration |

None of these require animation, facial rigging, or a second art pipeline. That is deliberate — the spec cut full 3D in-race characters for exactly this reason.

---

## 5. The five required presentations

| Presentation | First read | Second | Third |
|---|---|---|---|
| **Character select** | Silhouette/portrait of the selected pilot | Their aircraft, large, beside or behind them | Stats + drift profile + ultimate name |
| **Aircraft+pilot pairing** | The pair as one unit | Livery difference between pairings | Stat delta, only if comparing |
| **Garage / hangar** | The aircraft at three-quarter angle, lit | The pilot standing at the nose | Livery and drift-profile chips |
| **Profile panel** | Portrait | Personality line ("chains forever") | Numeric drift parameters, small and last |
| **Podium / victory** | Winner's plane and pilot | Position order, 2–4 slots | Lap times and Flow peak |

---

## 6. What we must produce

| Asset | Spec |
|---|---|
| Pilot card art | 1 per character, 4–6 total, in the project's pixel-textured style, roughly 3:4 |
| Pilot 3D model | Owner-supplied (format unknown — **blocking question**) |
| Idle pose / turntable | If supplied models are rigged, one idle loop; otherwise a static hero pose |
| Nameplate treatment | One design, reused, per UI spec |
| Card frame | One design, quantised to palette |

---

## Licensing review needed

| Item | Status |
|---|---|
| Endfield screenshots | Hypergryph rights. **Study only.** The `endfield-ui` project explicitly states its official images are unlicensed |
| Skydrifty artwork | Tastan Film Produktion. **Study only** |
| Owner-supplied pilot models | Must confirm authorship/third-party origin before shipping |
