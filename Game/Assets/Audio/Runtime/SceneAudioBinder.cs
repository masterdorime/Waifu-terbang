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
        void Start() => Bind(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        static void Bind(Scene scene, LoadSceneMode mode)
        {
            var runner = Object.FindFirstObjectByType<SimRunner>();
            if (runner == null) return;

            var rig = runner.GetComponent<AircraftAudioRig>();
            if (rig == null) rig = runner.gameObject.AddComponent<AircraftAudioRig>();
            rig.Bind(runner);
        }
    }
}
