# ASSET DELIVERY SPEC

For owner-supplied aircraft and pilot models. Follow this and assets import in one step; deviate and every asset costs a cleanup pass.

---

## 1. Format — the decision

**Deliver: FBX, binary, 2020.2 or newer.**

| Format | Verdict | Reason |
|---|---|---|
| **FBX (binary)** | **Required** | Unity's native interchange. Stores mesh, parts, materials, skeleton and animation in one file. Binary, not ASCII — ASCII FBX is slow and lossy in practice |
| `.blend` | Acceptable fallback | If FBX export is a hassle, send the `.blend`. Our pipeline exports it. Preserves everything |
| GLB / glTF | Acceptable fallback | Clean, but Unity needs an importer package. Only if FBX isn't possible |
| `.obj` | **Rejected** | No parts naming beyond object names, no skeleton, no materials beyond MTL |
| `.dae`, `.stl`, `.usdz` | **Rejected** | Wrong tool |

If you can only export one thing, export **FBX binary** and send the `.blend` alongside it as the source of truth.

---

## 2. Transform conventions

These are non-negotiable, because they are what make a model usable by code.

| Property | Value |
|---|---|
| Up axis | **+Y** |
| Forward axis | **+Z** (the nose points at +Z) |
| Scale | **1 unit = 1 metre**, scale baked to `1,1,1` on import |
| Rotation | **Applied/zeroed** — no residual rotation on the root |
| Pivot | Aircraft: **centre of mass**. Props: **base on the ground plane** |
| Modifiers | **Applied** before export (mirror, subsurf, bevel) |
| Hidden geometry | Deleted, not hidden |

**Why the pivot matters:** our flight sim applies bank, yaw and slip around the *centre of mass*. If the pivot sits at the tail or the nose, the plane will swing wrong under drift and no amount of code will fix it.

**Wingspan convention:** racing airframes 6–12 m. Record the actual number with the delivery — it goes into `PlaneProfile` and drives corridor collision clearance.

---

## 3. Part naming and separation

Aircraft must arrive as **separate, named meshes**. Our drift feedback and Flow display depend on it.

| Part | Required | Used for |
|---|---|---|
| `Fuselage` | yes | Main body |
| `WingL`, `WingR` | yes | Separate so ailerons and flex can be driven |
| `Tail` (or `StabL`/`StabR`/`Fin`) | yes | Pitch/rudder deflection |
| `Prop` or `Turbine` | yes | Spin, driven by throttle |
| **`Exhaust`** | **yes, mandatory** | **This is the Flow display.** It must be its own mesh so it can be tinted Inert→Overdrive. A flame baked into the fuselage texture cannot communicate chain state |
| `Canopy` | if present | Transparency is an optional detail |
| `Gear` | if present | Stowed by default; we race airborne |
| `Decal_*` | optional | Numerals, personal marks |

Pilot models: single skinned mesh plus an armature. Named mesh groups (`Head`, `Hair`, `Body`, `Outfit`) are appreciated for palette control, not required.

---

## 4. Geometry budget

| Asset | Tris | Note |
|---|---|---|
| Aircraft (hero) | ≤ **4,000** | 1,500–3,000 is the sweet spot |
| Aircraft (opponent LOD) | ≤ 1,500 | Same silhouette, less detail |
| Pilot model | ≤ **6,000** | Menus and podium only — never in-race, so it can be richer |
| Props | 200–1,500 | Matches the Lowbit pack's range |

Quads or tris both fine — we triangulate on import. **No subdivision surfaces, no n-gons.**

---

## 5. Textures

| Property | Value |
|---|---|
| Delivery | **Highest resolution you have** — PNG or TGA preferred, PSD welcome |
| Channels | **Albedo only.** Do not bake lighting, AO, or gradients into a second map |
| Colour space | sRGB |
| Power of two | Preferred, not required |
| What happens next | We downscale to 128–256 px, quantise to the 32-colour palette, and dither |

**Why send the high-res source:** the pixelator needs real detail to quantise from. A model delivered *already* at 128 px with hand-dithered gradients cannot be re-quantised cleanly and will fight the palette.

Do **not** pre-pixelate your models. That is one job, done one way, by one tool. Send clean assets; we apply the look.

---

## 6. Materials

- One material per logical part group, clearly named.
- No transparency tricks we cannot reproduce in a PSX shader (no parallax, no detail maps, no emission masks beyond Exhaust).
- No baked reflections, no chrome. Metal is a flat colour from the palette.

---

## 7. Rig and animation (pilot models only)

| Property | Value |
|---|---|
| Armature | One, single root bone |
| Bones | ≤ 40 |
| Bind pose | T-pose or A-pose, stated |
| Animation | One `.fbx` containing a single **idle** clip, 2–4 s, looping |
| Static fallback | **Also send the model in a hero pose**, in case the rig is unusable |

Aircraft do not need to be rigged. Control-surface deflection is driven in code by rotating the named part meshes.

---

## 8. Delivery package

One `.zip` per asset:

```
falkon/
  falkon.fbx
  falkon_textures/
    albedo.png
  README.txt
```

`README.txt` must state: **author**, **licence or permission basis**, **whether any third-party asset is used**, and the **wingspan** (aircraft) or **height** (pilot). If any of that is unknown, say "unknown" — do not leave it blank.

---

## 9. What we do not need

- Level-of-detail copies (we generate them)
- Collision meshes (collision is analytic — see the main spec §6.3)
- Lightmaps or light probes
- Cameras or lights in the file
- Source of any kind for third-party reference material

---

## 10. Fallback if the format is a problem

If none of this is exportable, send whatever you have — `.blend`, a folder of `.obj`, a Sketchfab link, screenshots. We will rebuild the model to the spec in-house and record it in `ASSET_INVENTORY.md`. It costs a day per aircraft; it is not a blocker.
