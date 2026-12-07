using System.IO;
using Sora.Gameplay;
using Sora.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Sora.UI.EditorTools
{
    /// <summary>
    /// Development-only: builds each menu in edit mode and renders it to a PNG.
    /// Run with -quit:
    ///   Unity.exe -batchmode -projectPath Game -executeMethod Sora.UI.EditorTools.MenuCapture.EditModeCaptureAll -quit
    /// </summary>
    public static class MenuCapture
    {
        const string OutputDir = "C:/Users/TRISTAN/AppData/Local/Temp/opencode";

        static readonly string[,] Scenes =
        {
            { "Assets/_Project/Scenes/MainMenu.unity", "sora-mainmenu.png" },
            { "Assets/_Project/Scenes/GameModeSelect.unity", "sora-gamemode-1080.png" },
            { "Assets/_Project/Scenes/PauseMenu.unity", "sora-pause-1080.png" },
            { "Assets/_Project/Scenes/CharacterSelect.unity", "sora-character-select.png" },
            { "Assets/_Project/Scenes/Garage.unity", "sora-garage.png" },
            { "Assets/_Project/Scenes/Results.unity", "sora-results.png" }
        };

        [MenuItem("Sora/UI/Capture All Menus")]
        public static void EditModeCaptureAll()
        {
            for (int i = 0; i < Scenes.GetLength(0); i++)
                Capture(Scenes[i, 0], Scenes[i, 1]);
        }

        [MenuItem("Sora/UI/Capture Main Menu (EditMode)")]
        public static void EditModeCapture()
        {
            Capture(Scenes[0, 0], Scenes[0, 1]);
        }

        [MenuItem("Sora/UI/Capture Game Mode (EditMode)")]
        public static void EditModeCaptureGameMode()
        {
            Capture("Assets/_Project/Scenes/GameModeSelect.unity", "sora-gamemode-1080.png", 1920, 1080);
            Capture("Assets/_Project/Scenes/GameModeSelect.unity", "sora-gamemode-720.png", 1280, 720);
        }

        [MenuItem("Sora/UI/Capture Pause Menu (EditMode)")]
        public static void EditModeCapturePause()
        {
            Capture("Assets/_Project/Scenes/PauseMenu.unity", "sora-pause-1080.png", 1920, 1080);
            Capture("Assets/_Project/Scenes/PauseMenu.unity", "sora-pause-720.png", 1280, 720);
        }

        [MenuItem("Sora/UI/Capture Results (EditMode)")]
        public static void EditModeCaptureResults()
        {
            RaceResultStore.Set(new RaceResult
            {
                SceneName = "Brazil",
                TrackName = "BRAZIL",
                Mode = "TIME TRIAL",
                TotalTime = 83.417f,
                BestLap = 27.471f,
                Laps = new[] { 27.842f, 28.104f, 27.471f },
                TotalLaps = 3,
                PeakFlow = 5,
                AverageSpeed = 104.4f,
                TopSpeed = 126.8f,
                DriftTime = 24.7f
            });

            Capture("Assets/_Project/Scenes/Results.unity", "sora-results-1080.png", 1920, 1080);
            Capture("Assets/_Project/Scenes/Results.unity", "sora-results-720.png", 1280, 720);
        }

        [MenuItem("Sora/UI/Capture Settings (EditMode)")]
        public static void EditModeCaptureSettings()
        {
            Capture("Assets/_Project/Scenes/Settings.unity", "sora-settings-1080.png", 1920, 1080);
            Capture("Assets/_Project/Scenes/Settings.unity", "sora-settings-720.png", 1280, 720);
        }

        [MenuItem("Sora/UI/Capture Settings Audio (EditMode)")]
        public static void EditModeCaptureSettingsAudio()
        {
            Capture("Assets/_Project/Scenes/Settings.unity", "sora-settings-audio-1080.png", 1920, 1080,
                screen => (screen as SettingsScreen)?.SelectTabForCapture(1));
            Capture("Assets/_Project/Scenes/Settings.unity", "sora-settings-audio-720.png", 1280, 720,
                screen => (screen as SettingsScreen)?.SelectTabForCapture(1));
        }

        [MenuItem("Sora/UI/Capture Local Music (EditMode)")]
        public static void EditModeCaptureMusic()
        {
            Capture("Assets/_Project/Scenes/Music.unity", "sora-music-1080.png", 1920, 1080);
            Capture("Assets/_Project/Scenes/Music.unity", "sora-music-720.png", 1280, 720);
        }

        [MenuItem("Sora/UI/Capture Character Select (EditMode)")]
        public static void EditModeCaptureCharacterSelect()
        {
            Capture("Assets/_Project/Scenes/CharacterSelect.unity", "sora-character-select-1080.png", 1920, 1080);
            Capture("Assets/_Project/Scenes/CharacterSelect.unity", "sora-character-select-720.png", 1280, 720);
        }

        static void Capture(string scenePath, string fileName, int width = 1920, int height = 1080,
            System.Action<MenuScreen> onBuilt = null)
        {
            EditorSceneManager.OpenScene(scenePath);

            var screen = Object.FindFirstObjectByType<MenuScreen>();
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var cam = Camera.main;

            if (screen == null || canvas == null || cam == null)
            {
                Debug.Log("[MenuCapture] ERROR: missing screen/canvas/camera in " + scenePath);
                return;
            }

            screen.BuildForTest();
            onBuilt?.Invoke(screen);
            var backdrop = Object.FindFirstObjectByType<MenuBackdrop>();
            if (backdrop != null) backdrop.BuildForTest();

            var pilot = Object.FindFirstObjectByType<PilotStageController>();
            if (pilot != null)
            {
                pilot.SetVisible(true);
                pilot.RenderForCapture();
            }

            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null) scaler.enabled = false;

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            canvas.scaleFactor = width / 1920f;

            Canvas.ForceUpdateCanvases();
            foreach (var text in canvas.GetComponentsInChildren<TMPro.TMP_Text>(true))
                text.ForceMeshUpdate();
            Canvas.ForceUpdateCanvases();

            // Two passes: scene with post, then UI with post disabled. The runtime
            // menu UI is Screen Space Overlay, so DOF/bloom must never touch it.
            int oldMask = cam.cullingMask;
            cam.cullingMask = ~(1 << 5);
            var probe = Object.FindFirstObjectByType<ReflectionProbe>();
            int oldProbeMask = probe != null ? probe.cullingMask : ~0;
            if (probe != null)
            {
                probe.cullingMask = ~(1 << 5);
                probe.RenderProbe();
            }

            var sceneRt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var uiRt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var finalRt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);

            canvas.enabled = false;
            cam.targetTexture = sceneRt;
            cam.aspect = width / (float)height;
            cam.Render();

            canvas.enabled = true;
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = 5;

            var uiGo = new GameObject("UI Capture Camera");
            var uiCam = uiGo.AddComponent<Camera>();
            uiCam.CopyFrom(cam);
            uiCam.clearFlags = CameraClearFlags.SolidColor;
            uiCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            uiCam.cullingMask = 1 << 5;
            uiCam.targetTexture = uiRt;
            uiCam.depth = cam.depth + 1;
            var uiData = uiGo.AddComponent<UniversalAdditionalCameraData>();
            uiData.renderPostProcessing = false;
            canvas.worldCamera = uiCam;
            Canvas.ForceUpdateCanvases();
            uiCam.Render();

            Graphics.Blit(sceneRt, finalRt);
            var alphaMat = new Material(Shader.Find("Sora/BlitAlpha"));
            Graphics.Blit(uiRt, finalRt, alphaMat);
            Object.DestroyImmediate(alphaMat);

            RenderTexture.active = finalRt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutputDir, fileName), tex.EncodeToPNG());

            canvas.worldCamera = cam;
            canvas.enabled = true;
            cam.cullingMask = oldMask;
            if (probe != null) probe.cullingMask = oldProbeMask;
            cam.targetTexture = null;
            RenderTexture.active = null;

            Object.DestroyImmediate(uiGo);
            Object.DestroyImmediate(sceneRt);
            Object.DestroyImmediate(uiRt);
            Object.DestroyImmediate(finalRt);
            Object.DestroyImmediate(tex);

            Debug.Log("[MenuCapture] Wrote " + Path.Combine(OutputDir, fileName));
        }
    }
}
