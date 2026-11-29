# ASSET_INVENTORY

**Inspected:** 2026-11-29, `C:\Users\TRISTAN\Sora Circuit GP`
**Method:** recursive file listing excluding `.git`; explicit scan for `*.fbx *.obj *.glb *.gltf *.blend *.wav *.ogg *.mp3 *.png *.jpg *.tga *.psd *.anim *.controller *.shader *.mat`

---

## 1. Verdict

**There are no project assets.** The repository contains documentation only.

| Path | Size | Tracked | Notes |
|---|---|---|---|
| `.gitignore` | 0.8 KB | yes | Unity + local-config ignores |
| `docs/superpowers/specs/2026-11-29-sora-circuit-gp-design.md` | 21.8 KB | yes | Main spec |
| `docs/superpowers/specs/2026-11-29-drift-and-flow-design.md` | 11.6 KB | yes | Drift deep design |
| `opencode.json` | 2.1 KB | **no** | Local editor config, ignored deliberately (contains a credential) |

**Asset scan result: 0 files** matching every model, audio, image, animation, shader and material extension.

There is no Unity project yet — no `Assets/`, no `ProjectSettings/`, no `Packages/`. M0 has not started.

---

## 2. Reference material held outside the repository

| Item | Location | Status |
|---|---|---|
| Style reference, full body | `C:\Users\TRISTAN\OneDrive\Gambar\Screenshots\Screenshot 2026-11-29 155530.png` (349×630) | Owner-supplied **reference only**, not our asset, not in repo |
| Style reference, bust | `C:\Users\TRISTAN\OneDrive\Gambar\Screenshots\Screenshot 2026-11-29 155549.png` (501×682) | Same |

Both are third-party artwork used for style study. **They must not enter the repo or the build.**

---

## 3. Assets promised but not yet received

| Asset | Owner's statement | Blocking question |
|---|---|---|
| **Aircraft models** | "plane model, pilot model i provide" | Format (FBX / .blend / GLB / VRM?), rigging, count, texture resolution, origin/scale convention |
| **Pilot driver models** | Same | Format; rigged or static; whether they are the owner's own work or third-party licensed |

Until these arrive, M1 uses a greybox primitive (a box with a nose and two wings) — which is *correct* for the fun gate anyway. Art must not be a dependency of the M1 decision.

---

## 4. Assets that must be **created** (nothing exists)

| Category | Needed | Source strategy |
|---|---|---|
| Aircraft | 4–6 airframes + 1 greybox | Owner-supplied, plus candidates in [AIRCRAFT_REFERENCES.md](AIRCRAFT_REFERENCES.md) |
| Pilots | 4–6 3D models + 4–6 card illustrations | Owner-supplied models; cards illustrated or generated in-project style |
| Environment | Corridor, walls, floor, sky, distant ring | **Procedural** — the track compiler generates these |
| Props | ~10 archetypes, instanced hundreds of times | Lowbit pack + procedural rock/arch generation |
| Materials | 1 global palette + 1 dither set | VNTG palette import |
| UI | 6 screens, one card frame, one nameplate | New work, spec in [UI_REFERENCES.md](UI_REFERENCES.md) |
| VFX | Wingtip sparks, exhaust flame, speed lines, wall sparks, gate pass | New work, small |
| Animations | Drift tell (control surfaces), idle, podium | Small; likely procedural/transform-based |
| Audio | ~25 cues + 1 music loop | [AUDIO_REFERENCES.md](AUDIO_REFERENCES.md) |
| Fonts | 1 grotesque + 1 condensed, with app-embedding licence | **Unresolved** |

---

## 5. Inaccessible or unverified locations

- **No Unity install directories were inventoried.** Engine files are not project assets. Editors present at time of writing: `6000.4.4f1` (end-of-life, superseded) and `6000.3.29f1` (6.3 LTS, the pinned project version).
- **No search was performed outside this repository** other than the two screenshots the owner pointed at. If plane or pilot models exist elsewhere on the machine, this inventory does not know about them. Tell me the path and it gets recorded.
- **OneDrive folders were not enumerated.** Browsing a personal sync folder without being asked is out of scope; the two known screenshots are recorded by explicit owner reference.

---

## 6. Disk budget

43.7 GB free on `C:`. Allocations to watch:

| Item | Approx. |
|---|---|
| Unity project + `Library/` | 3–8 GB (Library is regenerated; excluded from VCS) |
| Lowbit pack (34 MB zip) | ~100 MB extracted |
| Sonniss GDC 2026 bundle | **7.47 GB** download; extract selectively, delete zips |
| Photon Fusion SDK | < 100 MB |
| Builds | 1–2 GB each |
| **Remaining margin** | tight but workable **if** Sonniss is downloaded selectively and `Library/` is periodically cleared |

---

## 7. Rules going forward

1. Every asset entering the project gets a row in this file: path, format, size, source, licence, verdict.
2. Third-party reference images stay **outside** `Assets/`. Only cleared assets cross that line.
3. Purchase receipts and licence texts are stored next to the asset pack, not in chat.
4. Original source files (`.blend`, `.psd`, `.wav`) are preserved outside `Assets/` in a `SourceAssets/` folder that is not built.
