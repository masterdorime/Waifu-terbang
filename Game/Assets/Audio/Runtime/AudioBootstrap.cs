using UnityEngine;
using Sora.Gameplay;

namespace Sora.Audio
{
    /// <summary>
    /// Creates the audio rig once per run. No scene edits and no changes to the
    /// flight simulation: it finds the existing SimRunner and attaches to it.
    /// </summary>
    public static class AudioBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (AudioManager.Instance != null) return;

            var go = new GameObject("SoraAudio");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<AudioManager>();          // Awake initializes the pool
            go.AddComponent<EnvironmentAudioController>();
            go.AddComponent<MusicController>();
            go.AddComponent<MusicOverlay>();
            go.AddComponent<RaceAudioController>();
            go.AddComponent<AudioSettingsController>();
            go.AddComponent<AudioSettingsOverlay>();
            go.AddComponent<SceneAudioBinder>();
            SceneAudioBinder.EnsureListener();

            var runner = Object.FindFirstObjectByType<SimRunner>();
            if (runner != null)
            {
                var rig = runner.gameObject.GetComponent<AircraftAudioRig>();
                if (rig == null) rig = runner.gameObject.AddComponent<AircraftAudioRig>();
                rig.Bind(runner);
            }
        }
    }
}
