using System.Collections;
using Sora.Audio;
using Sora.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Sora.UI
{
    /// <summary>
    /// Owns the in-race pause overlay. PauseMenu is loaded additively so the race
    /// scene and its simulation state survive; the overlay camera/listener are
    /// disabled and the gameplay listener is kept alive across pause/resume.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class GameplayPauseController : MonoBehaviour
    {
        public static GameplayPauseController Instance { get; private set; }

        public bool IsPaused => _paused;
        public string TrackLabel { get; private set; } = "RACE";

        bool _paused;
        bool _busy;
        bool _pauseAllowed = true;
        float _resumeGuard;
        string _gameplayScene;
        AudioListener[] _gameplayListeners = System.Array.Empty<AudioListener>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureInstance()
        {
            if (Instance != null) return;

            var go = new GameObject("GameplayPause");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<GameplayPauseController>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        public void SetPauseAllowed(bool allowed)
        {
            _pauseAllowed = allowed;
        }

        void Update()
        {
            if (!_pauseAllowed || _busy) return;

            if (_paused)
            {
                if (Time.unscaledTime >= _resumeGuard && PausePressed())
                    Resume();
                return;
            }

            if (Time.unscaledTime < _resumeGuard) return;
            if (!IsGameplayScene()) return;
            if (PausePressed()) RequestPause();
        }

        public void RequestPause()
        {
            if (_paused || _busy || !IsGameplayScene()) return;

            _gameplayScene = SceneManager.GetActiveScene().name;
            TrackLabel = TrackFor(_gameplayScene);
            _gameplayListeners = Object.FindObjectsByType<AudioListener>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            _busy = true;
            StartCoroutine(PauseRoutine());
        }

        public void Resume()
        {
            if (!_paused || _busy) return;
            StartCoroutine(ClosePauseRoutine(false, null));
        }

        public void Restart()
        {
            if (!_paused || _busy) return;
            StartCoroutine(ClosePauseRoutine(true, _gameplayScene));
        }

        public void QuitToMainMenu()
        {
            if (!_paused || _busy) return;
            StartCoroutine(ClosePauseRoutine(true, MenuNav.MainMenu));
        }

        IEnumerator PauseRoutine()
        {
            _busy = true;
            Time.timeScale = 0f;

            if (!Application.CanStreamedLevelBeLoaded(MenuNav.Pause))
            {
                Debug.LogWarning("[SoraPause] PauseMenu is not in Build Settings.");
                Time.timeScale = 1f;
                _busy = false;
                yield break;
            }

            var load = SceneManager.LoadSceneAsync(MenuNav.Pause, LoadSceneMode.Additive);
            if (load == null)
            {
                Time.timeScale = 1f;
                _busy = false;
                yield break;
            }

            while (!load.isDone) yield return null;

            PrepareOverlay();
            _paused = true;
            _busy = false;
            _resumeGuard = Time.unscaledTime + 0.2f;
        }

        IEnumerator ClosePauseRoutine(bool loadScene, string sceneName)
        {
            _busy = true;

            var pause = SceneManager.GetSceneByName(MenuNav.Pause);
            if (pause.IsValid() && pause.isLoaded)
            {
                var unload = SceneManager.UnloadSceneAsync(pause);
                while (unload != null && !unload.isDone) yield return null;
            }

            Time.timeScale = 1f;
            _paused = false;
            _busy = false;
            _resumeGuard = Time.unscaledTime + 0.25f;

            if (loadScene && !string.IsNullOrEmpty(sceneName))
            {
                SceneManager.LoadScene(sceneName);
                yield break;
            }

            SceneAudioBinder.EnsureListener();
        }

        void PrepareOverlay()
        {
            var pause = SceneManager.GetSceneByName(MenuNav.Pause);
            if (pause.IsValid())
            {
                foreach (var root in pause.GetRootGameObjects())
                {
                    foreach (var camera in root.GetComponentsInChildren<Camera>(true))
                        camera.enabled = false;

                    foreach (var listener in root.GetComponentsInChildren<AudioListener>(true))
                        listener.enabled = false;

                    foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                    {
                        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                        canvas.sortingOrder = 1000;
                    }
                }
            }

            // The additive scene callback may have selected the pause camera's listener.
            // Keep the gameplay listener active so audio survives resume.
            for (int i = 0; i < _gameplayListeners.Length; i++)
            {
                if (_gameplayListeners[i] != null)
                    _gameplayListeners[i].enabled = true;
            }

            if (_gameplayListeners.Length == 0)
                SceneAudioBinder.EnsureListener();
        }

        static bool PausePressed()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) return true;

            var gp = Gamepad.current;
            return gp != null && gp.startButton.wasPressedThisFrame;
        }

        static bool IsGameplayScene()
            => Object.FindFirstObjectByType<SimRunner>() != null;

        static string TrackFor(string scene)
        {
            if (string.IsNullOrEmpty(scene)) return "RACE";
            if (Contains(scene, "Brazil")) return "BRAZIL";
            if (Contains(scene, "Hairpin")) return "HAIRPIN";
            if (Contains(scene, "Flight")) return "FLIGHT TEST";
            return scene.ToUpperInvariant();
        }

        static bool Contains(string text, string value)
            => text.IndexOf(value, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
