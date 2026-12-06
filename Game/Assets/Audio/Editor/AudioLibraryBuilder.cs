#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Sora.Audio.EditorTools
{
    /// <summary>
    /// Builds the event library from the clips in Assets/Audio. Runs once when
    /// the asset is missing, and from Sora > Audio > Rebuild Event Library.
    /// </summary>
    [InitializeOnLoad]
    public static class AudioLibraryBuilder
    {
        const string AssetPath = "Assets/Audio/Resources/AudioEventLibrary.asset";

        static readonly HashSet<string> LoopIds = new HashSet<string>
        {
            "engine_low", "engine_mid", "engine_max",
            "drift_charge_low", "drift_charge_mid", "drift_charge_high",
            "drift_sustain", "boost_loop",
            "amb_canyon", "amb_hangar", "remote_engine"
        };

        static AudioLibraryBuilder()
        {
            EditorApplication.delayCall += Ensure;
        }

        static void Ensure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var lib = AssetDatabase.LoadAssetAtPath<AudioEventLibrary>(AssetPath);
            if (lib == null || lib.entries == null || lib.entries.Count == 0)
                Build();
        }

        [MenuItem("Sora/Audio/Rebuild Event Library")]
        public static void RebuildMenu() => Build();

        public static void Build()
        {
            string dir = Path.GetDirectoryName(AssetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var lib = AssetDatabase.LoadAssetAtPath<AudioEventLibrary>(AssetPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<AudioEventLibrary>();
                AssetDatabase.CreateAsset(lib, AssetPath);
            }

            lib.entries.Clear();
            AddFolder(lib, "Assets/Audio/Aircraft", AudioBus.Aircraft);
            AddFolder(lib, "Assets/Audio/Drift", AudioBus.DriftBoost);
            AddFolder(lib, "Assets/Audio/Boost", AudioBus.DriftBoost);
            AddFolder(lib, "Assets/Audio/Racing", AudioBus.RacingSFX);
            AddFolder(lib, "Assets/Audio/UI", AudioBus.UI);
            AddFolder(lib, "Assets/Audio/Environment", AudioBus.Environment);
            AddFolder(lib, "Assets/Audio/Music", AudioBus.Music);

            lib.entries.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            lib.Rebuild();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(
                "Assets/Audio/Resources/SoraAudioMixer.mixer");
            Debug.Log("[SoraAudio] Mixer loaded: " + (mixer != null));
            if (mixer != null)
            {
                foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
                {
                    var groups = mixer.FindMatchingGroups(bus.ToString());
                    Debug.Log("[SoraAudio]   bus " + bus + " groups=" + (groups != null ? groups.Length : 0));
                }
                Debug.Log("[SoraAudio]   set MasterVolume -> " + mixer.SetFloat("MasterVolume", -6f));
            }

            Debug.Log("[SoraAudio] Event library rebuilt: " + lib.entries.Count + " entries.");
        }

        static void AddFolder(AudioEventLibrary lib, string folder, AudioBus bus)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;

            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.IndexOf("/Resources/", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) continue;

                string id = Path.GetFileNameWithoutExtension(path);
                bool loop = LoopIds.Contains(id);
                bool remote = id.StartsWith("remote_", StringComparison.OrdinalIgnoreCase);

                var entry = new AudioEventLibrary.Entry
                {
                    id = id,
                    clip = clip,
                    bus = remote ? AudioBus.Multiplayer : bus,
                    loop = loop,
                    spatial = remote,
                    volume = VolumeFor(id),
                    pitchRange = id.StartsWith("ui_", StringComparison.OrdinalIgnoreCase)
                        ? new Vector2(0.98f, 1.02f)
                        : Vector2.one,
                    cooldown = loop ? 0f : (id.StartsWith("ui_", StringComparison.OrdinalIgnoreCase) ? 0.02f : 0.04f),
                    maxVoices = loop ? 1 : 3
                };

                lib.entries.Add(entry);
            }
        }

        static float VolumeFor(string id)
        {
            if (id.StartsWith("engine_", StringComparison.OrdinalIgnoreCase)) return 0.90f;
            if (id.StartsWith("drift_", StringComparison.OrdinalIgnoreCase)) return 0.90f;
            if (id.StartsWith("boost_", StringComparison.OrdinalIgnoreCase)) return 0.90f;
            if (id.StartsWith("flow_", StringComparison.OrdinalIgnoreCase)) return 0.85f;
            if (id.StartsWith("ui_", StringComparison.OrdinalIgnoreCase)) return 0.85f;
            if (id.StartsWith("count_", StringComparison.OrdinalIgnoreCase)) return 0.90f;
            if (id.StartsWith("hit_", StringComparison.OrdinalIgnoreCase)) return 0.85f;
            if (id.StartsWith("amb_", StringComparison.OrdinalIgnoreCase)) return 1.00f;
            if (id.StartsWith("remote_", StringComparison.OrdinalIgnoreCase)) return 0.80f;
            return 0.90f;
        }
    }
}
#endif
