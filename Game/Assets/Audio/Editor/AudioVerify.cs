#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using System.IO;

namespace Sora.Audio.EditorTools
{
    public static class AudioVerify
    {
        public static void Run()
        {
            var lib = AssetDatabase.LoadAssetAtPath<AudioEventLibrary>(
                "Assets/Audio/Resources/AudioEventLibrary.asset");
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(
                "Assets/Audio/Resources/SoraAudioMixer.mixer");

            Debug.Log("[SoraVerify] library=" + (lib != null) + " mixer=" + (mixer != null));
            if (mixer != null)
            {
                bool setOk = mixer.SetFloat("MasterVolume", -6f);
                bool getOk = mixer.GetFloat("MasterVolume", out float v);
                bool bogusGet = mixer.GetFloat("DefinitelyNotAParam", out float bv);
                bool bogusSet = mixer.SetFloat("DefinitelyNotAParam", 0f);
                Debug.Log("[SoraVerify] mixer SetFloat=" + setOk + " GetFloat=" + getOk + " value=" + v
                          + " | bogus Get=" + bogusGet + " Set=" + bogusSet);
            }
            if (lib == null) return;

            int nullClips = 0, loops = 0;
            int[] busCounts = new int[8];
            foreach (var e in lib.entries)
            {
                if (e == null || e.clip == null) { nullClips++; continue; }
                if (e.loop) loops++;
                busCounts[(int)e.bus]++;
            }
            Debug.Log("[SoraVerify] entries=" + lib.entries.Count
                      + " nullClips=" + nullClips + " loops=" + loops);
            for (int i = 0; i < busCounts.Length; i++)
                Debug.Log("[SoraVerify] bus " + (AudioBus)i + " = " + busCounts[i]);

            var go = new GameObject("SoraAudioVerify");
            try
            {
                var mgr = go.AddComponent<AudioManager>();
                mgr.Initialize();
                Debug.Log("[SoraVerify] mgr library=" + (mgr.Library != null)
                          + " mixer=" + (mgr.Mixer != null));

                var handle = mgr.Play("ui_confirm", null, 0.5f);
                Debug.Log("[SoraVerify] play ui_confirm -> " + (handle != null && handle.source != null)
                          + " clip=" + (handle != null && handle.source.clip != null
                              ? handle.source.clip.name : "none"));

                var engine = mgr.PlayLoop("engine_mid", 0f);
                Debug.Log("[SoraVerify] loop engine_mid -> " + (engine != null)
                          + " loop=" + (engine != null && engine.source.loop));

                // custom music: copy, resolve, persist, clear
                string sample = Path.GetFullPath("Assets/Audio/UI/ui_confirm.wav");
                bool stored = CustomMusicService.Set(MusicState.Menu, sample);
                string resolved = CustomMusicService.PathFor(MusicState.Menu);
                bool exists = !string.IsNullOrEmpty(resolved) && File.Exists(resolved);
                Debug.Log("[SoraVerify] custom music set=" + stored + " exists=" + exists
                          + " file=" + (exists ? Path.GetFileName(resolved) : "none"));
                CustomMusicService.Clear(MusicState.Menu);
                Debug.Log("[SoraVerify] custom music cleared=" + !CustomMusicService.Has(MusicState.Menu));

                Debug.Log("[SoraVerify] state mapping Circuit=" + MusicController.StateFor("Circuit")
                          + " MainMenu=" + MusicController.StateFor("MainMenu")
                          + " Results=" + MusicController.StateFor("Results"));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
#endif
