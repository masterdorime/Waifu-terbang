using UnityEngine;
using UnityEngine.InputSystem;

namespace Sora.Audio
{
    /// <summary>
    /// Developer audio panel (F8). Exercises the real settings path: sliders ->
    /// AudioManager -> mixer / fallback, saved to PlayerPrefs. This is a dev
    /// tool, not the shipping menu UI.
    /// </summary>
    public class AudioSettingsOverlay : MonoBehaviour
    {
        bool _open;
        AudioSettingsController _settings;

        void Awake()
        {
            _settings = GetComponent<AudioSettingsController>();
            if (_settings == null) _settings = gameObject.AddComponent<AudioSettingsController>();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f8Key.wasPressedThisFrame)
            {
                _open = !_open;
                if (!_open) AudioSettingsStore.Save();
            }
        }

        void OnApplicationQuit() => AudioSettingsStore.Save();

        void OnGUI()
        {
            if (!_open || _settings == null) return;

            GUILayout.BeginArea(new Rect(16f, 16f, 320f, 380f), GUI.skin.window);
            GUILayout.Label("Audio (F8)  -  saved on close");

            _settings.SetMaster(Slider("Master", AudioSettingsStore.Get(AudioBus.Master)));
            _settings.SetMusic(Slider("Music", AudioSettingsStore.Get(AudioBus.Music)));
            _settings.SetAircraft(Slider("Aircraft", AudioSettingsStore.Get(AudioBus.Aircraft)));
            _settings.SetRacingSfx(Slider("Racing SFX", AudioSettingsStore.Get(AudioBus.RacingSFX)));
            _settings.SetDriftBoost(Slider("Drift & Boost", AudioSettingsStore.Get(AudioBus.DriftBoost)));
            _settings.SetUi(Slider("UI", AudioSettingsStore.Get(AudioBus.UI)));
            _settings.SetEnvironment(Slider("Environment", AudioSettingsStore.Get(AudioBus.Environment)));

            bool muted = GUILayout.Toggle(AudioSettingsStore.Muted, "Mute all");
            if (muted != AudioSettingsStore.Muted) _settings.SetMuted(muted);

            if (GUILayout.Button("Reset defaults"))
            {
                AudioSettingsStore.ResetToDefaults();
                if (AudioManager.Instance != null) AudioSettingsStore.Apply(AudioManager.Instance);
            }

            GUILayout.EndArea();
        }

        static float Slider(string label, float value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(110f));
            float v = GUILayout.HorizontalSlider(value, 0f, 1f);
            GUILayout.Label(Mathf.RoundToInt(v * 100f) + "%", GUILayout.Width(44f));
            GUILayout.EndHorizontal();
            return v;
        }
    }
}
