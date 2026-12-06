using UnityEngine;
using UnityEngine.InputSystem;

namespace Sora.Audio
{
    /// <summary>
    /// Developer panel (F7) for player-supplied music. This is the fallback UI;
    /// the shipping menu can call CustomMusicService and MusicController directly.
    /// </summary>
    public class MusicOverlay : MonoBehaviour
    {
        static readonly MusicState[] Slots =
        {
            MusicState.Global, MusicState.Menu, MusicState.Garage,
            MusicState.Lobby, MusicState.Race, MusicState.Results
        };

        bool _open;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f7Key.wasPressedThisFrame) _open = !_open;
        }

        void OnGUI()
        {
            if (!_open) return;

            GUILayout.BeginArea(new Rect(352f, 16f, 430f, 340f), GUI.skin.window);
            GUILayout.Label("Custom music (F7) - plays from this device only");

            foreach (var state in Slots)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(state.ToString(), GUILayout.Width(72f));
                GUILayout.Label(CustomMusicService.DisplayName(state), GUILayout.Width(180f));

                if (GUILayout.Button("Choose", GUILayout.Width(64f)))
                {
                    string path = FilePicker.OpenAudioFile("Choose music for " + state);
                    if (!string.IsNullOrEmpty(path) &&
                        !CustomMusicService.Set(state, path))
                        Debug.LogWarning("[SoraMusic] Could not use that file.");
                }

                if (GUILayout.Button("Clear", GUILayout.Width(52f)))
                    CustomMusicService.Clear(state);

                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Open music folder")) CustomMusicService.OpenFolder();
            if (GUILayout.Button("Clear all")) CustomMusicService.ClearAll();
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label("Files are copied to local app data. Nothing is uploaded.");

            GUILayout.EndArea();
        }
    }
}
