using UnityEngine;
using UnityEngine.SceneManagement;
using Sora.Gameplay;

namespace Sora.Audio
{
    /// <summary>
    /// Re-attaches the aircraft rig whenever a scene with a SimRunner loads.
    /// The audio manager itself survives scene changes.
    /// </summary>
    public class SceneAudioBinder : MonoBehaviour
    {
        void OnEnable() => SceneManager.sceneLoaded += Bind;
        void OnDisable() => SceneManager.sceneLoaded -= Bind;
        void Start()
        {
            EnsureListener();
            Bind(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void Bind(Scene scene, LoadSceneMode mode)
        {
            EnsureListener();

            var runner = Object.FindFirstObjectByType<SimRunner>();
            if (runner == null) return;

            var rig = runner.GetComponent<AircraftAudioRig>();
            if (rig == null) rig = runner.gameObject.AddComponent<AircraftAudioRig>();
            rig.Bind(runner);
        }

        /// <summary>
        /// Gameplay scenes ship without an AudioListener; menu cameras have one.
        /// Keep exactly one active listener in every scene, preferring the active camera.
        /// </summary>
        public static void EnsureListener()
        {
            var listeners = Object.FindObjectsByType<AudioListener>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            AudioListener keep = null;
            for (int i = 0; i < listeners.Length; i++)
            {
                var candidate = listeners[i];
                if (candidate == null || !candidate.enabled) continue;

                var camera = candidate.GetComponent<Camera>();
                if (camera != null && camera == Camera.main)
                {
                    keep = candidate;
                    break;
                }

                if (keep == null) keep = candidate;
            }

            if (keep == null && listeners.Length > 0) keep = listeners[0];

            if (keep == null)
            {
                var camera = Camera.main;
                if (camera == null)
                {
                    var cameras = Object.FindObjectsByType<Camera>(
                        FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                    if (cameras.Length > 0) camera = cameras[0];
                }

                if (camera != null)
                {
                    keep = camera.gameObject.AddComponent<AudioListener>();
#if UNITY_EDITOR
                    Debug.Log("[SoraAudio] AudioListener added to " + camera.name + ".");
#endif
                }
                else if (AudioManager.Instance != null)
                {
                    keep = AudioManager.Instance.gameObject.AddComponent<AudioListener>();
#if UNITY_EDITOR
                    Debug.Log("[SoraAudio] AudioListener added to the persistent rig.");
#endif
                }
            }

            if (keep == null) return;

            keep.enabled = true;
            for (int i = 0; i < listeners.Length; i++)
            {
                if (listeners[i] != null && listeners[i] != keep)
                    listeners[i].enabled = false;
            }
        }
    }
}
