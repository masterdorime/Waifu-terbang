# Sora Circuit GP - Audio System

## What exists

| Piece | Path |
|---|---|
| Clips | `Game/Assets/Audio/{Aircraft,Drift,Boost,Racing,UI,Environment}` |
| Mixer | `Game/Assets/Audio/Resources/SoraAudioMixer.mixer` |
| Event library | `Game/Assets/Audio/Resources/AudioEventLibrary.asset` |
| Runtime | `Game/Assets/Audio/Runtime/` |
| Editor tools | `Game/Assets/Audio/Editor/` |

42 events, 8 mixer buses, 40-voice pool. No scene edits and no changes to
`FlightSim`, `PlaneState`, `PlaneProfile` or `RacingAssist`.

## Runtime flow

`AudioBootstrap` runs once after the first scene loads and creates a
`DontDestroyOnLoad` object with:

- `AudioManager` - library lookup, voice pool, bus routing, fades
- `EnvironmentAudioController` - canyon / hangar bed
- `MusicController` - state hooks (no tracks yet)
- `RaceAudioController` - countdown, checkpoint, lap, finish
- `AudioSettingsController` - slider API

It then finds the scene's `SimRunner` and attaches `AircraftAudioRig`, which
adds `SimAudioEvents`, `AircraftAudioController`, `DriftAudioController` and
`BoostAudioController`.

## Simulation mapping

`SimAudioEvents` only reads state. It derives:

| Event | Source |
|---|---|
| Drift start / release | `wasDrifting` edge; release reports the last tier |
| Tier change | `tier` while drifting |
| Boost start / end | `IsBoosting` |
| Nitro start / end | `nitroTimer` |
| Barrel roll | `barrelTimer` |
| Reversal | `pivoting` |
| Flow change | `flow` |

The engine has no RPM in the sim, so `AircraftAudioController` derives a
virtual RPM:

```
rpm = throttle * 0.55 + (speed / topSpeedReference) * 0.45
rpm = lerp(rpm, target, 1 - exp(-4 * dt))
```

Three steady-state loops (`engine_low/mid/max`) crossfade by RPM. Boost and
nitro push the target toward max and add a small gain lift.

## Mixer buses

`Master, Music, Aircraft, RacingSFX, DriftBoost, UI, Environment, Multiplayer`

Each is exposed as `<Bus>Volume` in dB. `AudioSettingsStore` converts the
linear 0..1 slider value with `20 * log10(v)` and writes the mixer parameter.
Values persist in `PlayerPrefs` under `sora.audio.*` and are restored on boot.

If a mixer parameter cannot be written (for example a headless process with no
audio device), `AudioManager` falls back to scaling source gains, so the
settings still work.

## Adding a sound

1. Drop the WAV into `Game/Assets/Audio/<BusFolder>/`.
2. Name it with the event id, e.g. `ui_cancel.wav` -> id `ui_cancel`.
3. Run **Sora > Audio > Rebuild Event Library**.
4. Play it with `Sfx.Play("ui_cancel")` or `AudioManager.Instance.Play(...)`.

The builder sets the bus from the folder, marks known loops, and marks
`remote_*` as spatial on the Multiplayer bus. To change volume, pitch range,
cooldown or max voices, edit the entry in `AudioEventLibrary.asset`.

A loop is only automatic for the ids in `LoopIds` in `AudioLibraryBuilder`.
Anything else is treated as a one-shot.

## Settings API

`AudioSettingsController` exposes `SetMaster`, `SetMusic`, `SetAircraft`,
`SetRacingSfx`, `SetDriftBoost`, `SetUi`, `SetEnvironment`, `SetMuted`, plus
getters for slider initial values. Call `ApplySaved()` on the settings screen so
sliders show the loaded values.

A developer panel is built in: **press F8 in Play mode**. It has sliders for
every bus, mute and reset. Changes go through the same path the shipping menu
will use, and are saved when the panel closes or the app quits.

No shipping settings screen exists yet: the menu scenes are not in the project.

## Custom music (player-supplied)

Players can use their own music files. Nothing is uploaded: chosen files are
copied into `Application.persistentDataPath/CustomMusic` and referenced from
`custom_music.json` in the same local folder.

- **F7** opens the dev panel: one slot per state (Global, Menu, Garage, Lobby,
  Race, Results), Choose / Clear, open folder, clear all.
- Supported: `.mp3`, `.ogg`, `.wav`, `.aiff`. Unsupported formats are rejected.
- `Global` is the fallback for any state without its own track.
- Scene names pick the state automatically (`MusicController.StateFor`):
  MainMenu/Menu/Character -> Menu, Garage -> Garage, Lobby/Versus -> Lobby,
  Circuit/Flight/Hairpin/Race -> Race, Results -> Results.
- No bundled music. The game is silent until a player adds a track, unless a
  licensed `MusicLibrary.asset` is added to Resources later.

### API for the shipping UI

```csharp
string path = FilePicker.OpenAudioFile("Choose race music");
CustomMusicService.Set(MusicState.Race, path);
CustomMusicService.Clear(MusicState.Race);
string label = CustomMusicService.DisplayName(MusicState.Race);
CustomMusicService.OpenFolder();
```

`MusicController` handles crossfades and reloads automatically when a slot
changes. The F7 panel is a development fallback, not the shipping screen.

### Platform note

The native picker is Windows-only (`comdlg32`). Other platforms need a
cross-platform file browser; `CustomMusicService` and `MusicController` do not.

## Placeholders and gaps

| Area | State |
|---|---|
| Race checkpoint / lap / finish | Placeholder mapping: `ui_confirm`, `ui_notify`, `count_go + boost_end`. Dedicated cues were cut in review and not rebuilt |
| Music | No bundled tracks. Player-supplied local music works via F7; licensed `MusicLibrary` optional |
| Remote aircraft | `remote_engine` and `remote_passby` are spatial and on Multiplayer, but there is no netcode or remote player object to attach them |
| UI screens | No menu / garage / lobby scenes yet, so `UIAudioController` is not wired to buttons |
| Source quality | Built from HQ Freesound preview MP3s; replace with original WAVs in `audio-review/picks/` and rebuild for final |

## Testing

- EditMode suite: **53/53 passing** after the audio import.
- PlayMode suite: **1/1 passing** - `AudioMixerTests.EveryBusParameterIsExposedAndWritable`
  loads the mixer in Play mode, writes every `<Bus>Volume` parameter, reads it
  back and asserts the new value.
- `Sora.Audio.EditorTools.AudioVerify.Run` checks: library loads, 42 entries,
  0 null clips, correct bus counts, one-shot playback, loop playback.
- Mixer import checks: all 8 buses resolve with `FindMatchingGroups`.

The mixer is authored by Unity (via `MixerBuilder`) and its placeholder
exposed-parameter names are rewritten to `<Bus>Volume` by
`audio-review/tools/fix_mixer_names.py`; `fix_mixer_views.py` populates the
Mixer window's group view. Re-run both after rebuilding the mixer.

## Licences

See `docs/AUDIO_CREDITS.md`.
