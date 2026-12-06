using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sora.Audio
{
    /// <summary>Canyon or hangar bed, crossfaded on scene change.</summary>
    public class EnvironmentAudioController : MonoBehaviour
    {
        AudioHandle _loop;
        string _current;

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void Start() => Apply(SceneManager.GetActiveScene().name);

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Apply(scene.name);

        void Apply(string scene)
        {
            if (AudioManager.Instance == null) return;

            bool hangar = scene.IndexOf("Hangar", System.StringComparison.OrdinalIgnoreCase) >= 0
                       || scene.IndexOf("Lobby", System.StringComparison.OrdinalIgnoreCase) >= 0;
            string id = hangar ? "amb_hangar" : "amb_canyon";
            if (id == _current && _loop != null && _loop.active) return;

            if (_loop != null) AudioManager.Instance.FadeTo(_loop, 0f, 0.7f, true);
            _current = id;
            _loop = AudioManager.Instance.PlayLoop(id, 0f);
            AudioManager.Instance.FadeTo(_loop, 0.55f, 1.2f);
        }
    }

    /// <summary>
    /// Music state machine. No tracks are imported yet, so Play takes a library
    /// id once music_* entries exist. The bus and crossfade are wired now.
    /// </summary>
    public class MusicController : MonoBehaviour
    {
        AudioHandle _track;

        public void Play(string id, float fadeSeconds = 1.5f)
        {
            if (AudioManager.Instance == null) return;
            if (_track != null) AudioManager.Instance.FadeTo(_track, 0f, fadeSeconds, true);
            _track = AudioManager.Instance.PlayLoop(id, 0f);
            AudioManager.Instance.FadeTo(_track, 0.7f, fadeSeconds);
        }

        public void Stop(float fadeSeconds = 1.5f)
        {
            if (_track != null && AudioManager.Instance != null)
                AudioManager.Instance.FadeTo(_track, 0f, fadeSeconds, true);
            _track = null;
        }
    }
}
