# Development Environment

Machine-specific setup that the project depends on. Written down because it cost a day to discover.

---

## Pinned versions

| Thing | Version | Where it is enforced |
|---|---|---|
| Unity Editor | **6000.3.29f1 (6.3 LTS)** | `Game/ProjectSettings/ProjectVersion.txt` |
| Render pipeline | URP 17.3.0 | `Game/Packages/manifest.json` |
| Input | Input System 1.20.1 | manifest |
| Splines | 2.9.2 | manifest |
| Test Framework | 1.6.0 | manifest |

**Do not upgrade the editor without checking Photon Fusion's support matrix.** At the time of writing it lists `2021.3.45 / 2022.3.45 / 6.0.x / 6.3.x`. See spec §4.1 for the full policy.

---

## Hardware baseline

| | |
|---|---|
| CPU | i7-13650HX |
| RAM | 11.7 GB usable |
| GPU | RTX 4060 Laptop (~8 GB) |
| Disk | C: only, and it runs tight — see below |

---

## Known failure: `ERROR_COMMITMENT_LIMIT` on first import

**Symptom.** Unity exits with code 1 during the first project import. The log contains:

```
Failed to create CoreCLR, HRESULT: 0x8007000E     (E_OUTOFMEMORY)
Failed to load the dll ... HRESULT: 0x800705AF    (ERROR_COMMITMENT_LIMIT)
bee_backend: error: Couldn't launch process ...
"The paging file is too small for this operation to complete."
```

**Cause.** Windows commit limit = RAM + page file. This machine had a **fixed 18 GB page file** (`AutomaticManagedPagefile = False`), giving a 29.7 GB commit limit. Unity 6's Bee importer fans out one compiler process per assembly; each needs committed memory. With only ~2.6 GB of commit free it dies, at a different step each attempt.

**What actually fixed it.** Two things, in this order:

1. Freeing RAM/commit by stopping WSL — `wsl --shutdown` released several GB. Commit headroom went from 2.6 GB to 10.2 GB.
2. Freeing disk (12.5 GB reclaimed from Temp and stale caches).

**What did not fix it.**
- Retrying (nondeterministic failure, same code).
- `-job-worker-count 1` — the Bee backend spawns its own `cmd.exe` helpers and ignores it.

**Permanent fix for a fresh machine.** Make the page file system-managed, or at least 32 GB, in an **elevated** PowerShell, then reboot:

```powershell
$cs = Get-WmiObject Win32_ComputerSystem -EnableAllPrivileges
$cs.AutomaticManagedPagefile = $true
$cs.Put()
```

**Also required for headless runs:** plenty of *disk*, because the page file and `Library/` both live on C:.

---

## Disk pressure

The project itself is modest. Everything else on this machine is not.

| Item | Size | Note |
|---|---|---|
| Unity 6.3 editor | 7.8 GB | required |
| `Game/Library` | ~2 GB, grows to 5–8 GB | **gitignored, regenerate at will** |
| Unity 6.4.4f1 editor | 7.4 GB | **end-of-life, delete it** |
| Docker WSL disk | 20.6 GB | grows, never shrinks on its own |
| `hiberfil.sys` | 4.7 GB | `powercfg /h off` to reclaim |
| Minecraft saves / recordings | ~8 GB | user data |

**Rules.**
- `Game/Library/` is a cache. Delete it freely; Unity rebuilds it.
- Do not commit anything under `Library/`, `Temp/`, `Logs/`, `UserSettings/`.
- Before a large install, run `wsl --shutdown` — it affects both commit limit and lock state on Temp files.

---

## Worktrees and missing local files

A `git worktree` checks out **tracked files only**. Every gitignored file is absent, including
`opencode.json` — the editor/model config, which holds an API key. A new worktree therefore
starts with no config and the agent appears "broken".

Unity's ignored folders (`Library/`, `Logs/`, `UserSettings/`, `*.csproj`, `.vscode/`) are
regenerated on first open and need no action. Only `opencode.json` must be copied:

```powershell
.\scripts\sync-local-files.ps1 -Destination "C:\path\to\worktree"
```

These files are gitignored deliberately. Never commit them, and never copy them into a
published repository.

---

## Running things headlessly

Import / compile check:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe" `
  -batchmode -nographics -projectPath "Game" -quit `
  -logFile "$env:TEMP\import.log"
```

EditMode tests:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe" `
  -batchmode -nographics -projectPath "Game" `
  -runTests -testPlatform EditMode `
  -testResults "$env:TEMP\results.xml" -logFile "$env:TEMP\tests.log"
```

Grep the log for `error CS`; grep the results XML for `failed`.

---

## Third-party source notes

`Game/Assets/ThirdParty/VNTG` is the VNTG PSX shader pack (Unlicense / CC0).

Two local modifications were required and **must not be reverted on update**:

1. **Assembly definitions removed** (`ColbyO.VNTG.asmdef`, `.Editor.asmdef`, `.Example.asmdef`). They reference Unity package assemblies by GUID from the author's project; those GUIDs don't resolve here, so the runtime assembly never linked and ~90 CS0234/CS0246 errors appeared. Dropping the asmdefs compiles everything into the default assemblies.
2. **Two editor shaders patched** — `ColorBarShader.shader` and `ColorWheelShader.shader` hardcode `Assets/ColbyO/VNTG/...`; rewritten to `Assets/ThirdParty/VNTG/...`.
3. **`VNTGPipelineSetup.cs` dialog disabled.** On first load the pack prompts "switch to the included Render Pipeline asset?" and, if accepted, sets **both** `GraphicsSettings.defaultRenderPipeline` and `QualitySettings.renderPipeline` to `VNTG_RPAsset`. That asset is **broken as shipped in the GitHub repo**: all four entries in its `m_RendererDataList` point at renderer assets that do not exist, so URP reports `Default Renderer is missing ... VNTG_RPAsset` and the Game view renders black. The prompt is now short-circuited.

**Consequence:** never assign `VNTG_RPAsset`. Use `Assets/Settings/PC_RPAsset` + `PC_Renderer`, and add the pack's PSX/CRT renderer features to **that** renderer deliberately.

If the Game view is black, check in this order:

1. Project Settings → **Graphics** → Default Render Pipeline = `PC_RPAsset`
2. Project Settings → **Quality** → Render Pipeline Asset (active level) = `PC_RPAsset`
3. Console message naming any *other* RP asset — that is the one doing the damage.

Verified compiling and rendering on 6.3.29f1.
