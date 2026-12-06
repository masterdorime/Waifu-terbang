using Sora.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI.EditorTools
{
    /// <summary>
    /// Headless runtime smoke pass. Enters play mode, lets the menu build, then asserts the
    /// shell exists and no errors were logged. Run without -quit:
    ///   Unity.exe -batchmode -nographics -projectPath Game -executeMethod Sora.UI.EditorTools.MenuSmokeTest.Run
    /// </summary>
    public static class MenuSmokeTest
    {
        static int _frames;
        static bool _failed;

        /// <summary>Runs with -quit; builds the screen and diorama in edit mode and inspects them.</summary>
        static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/MainMenu.unity",
            "Assets/_Project/Scenes/GameModeSelect.unity",
            "Assets/_Project/Scenes/PauseMenu.unity",
            "Assets/_Project/Scenes/CharacterSelect.unity",
            "Assets/_Project/Scenes/Garage.unity",
            "Assets/_Project/Scenes/Results.unity",
            "Assets/_Project/Scenes/Settings.unity",
            "Assets/_Project/Scenes/Music.unity"
        };

        [MenuItem("Sora/UI/EditMode Build Smoke")]
        public static void EditModeBuild()
        {
            _failed = false;
            Application.logMessageReceived += OnLog;

            foreach (string scenePath in Scenes)
                Smoke(scenePath);

            if (MenuFonts.Instance == null) { _failed = true; Debug.Log("[MenuSmoke] FAIL no MenuFonts"); }
            if (MenuFonts.Display == null) { _failed = true; Debug.Log("[MenuSmoke] FAIL no display font"); }
            if (MenuFonts.Body == null) { _failed = true; Debug.Log("[MenuSmoke] FAIL no body font"); }
            if (MenuFonts.Mono == null) { _failed = true; Debug.Log("[MenuSmoke] FAIL no mono font"); }
            if (MenuSession.PilotCount < 1) { _failed = true; Debug.Log("[MenuSmoke] FAIL empty roster"); }

            Debug.Log("[MenuSmoke] EDITMODE " + (_failed ? "FAIL" : "PASS") +
                      " fonts=" + (MenuFonts.Instance != null) + " pilots=" + MenuSession.PilotCount);

            if (Application.isBatchMode) EditorApplication.Exit(_failed ? 1 : 0);
        }

        static void Smoke(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath);
            var screen = Object.FindFirstObjectByType<MenuScreen>();
            var backdrop = Object.FindFirstObjectByType<MenuBackdrop>();
            var canvas = Object.FindFirstObjectByType<Canvas>();

            try
            {
                if (screen != null) screen.BuildForTest();
                if (backdrop != null) backdrop.BuildForTest();
            }
            catch (System.Exception exception)
            {
                _failed = true;
                Debug.Log("[MenuSmoke] FAIL " + scenePath + " exception: " + exception);
            }

            int children = canvas != null ? canvas.transform.childCount : 0;
            int dioramaChildren = backdrop != null ? backdrop.transform.childCount : 0;

            if (screen == null) { _failed = true; Debug.Log("[MenuSmoke] FAIL " + scenePath + " no screen"); }
            if (canvas == null) { _failed = true; Debug.Log("[MenuSmoke] FAIL " + scenePath + " no Canvas"); }
            if (children < 10) { _failed = true; Debug.Log("[MenuSmoke] FAIL " + scenePath + " children=" + children); }
            // MainMenu is a real 3D scene and has no MenuBackdrop; only scenes that use
            // the procedural diorama are expected to build it.
            if (backdrop != null && dioramaChildren < 1)
            { _failed = true; Debug.Log("[MenuSmoke] FAIL " + scenePath + " diorama=" + dioramaChildren); }

            Debug.Log("[MenuSmoke] " + scenePath + " children=" + children + " diorama=" + dioramaChildren);

            if (scenePath.Contains("MainMenu"))
            {
                LogMaterial("Ground");
                LogMaterial("Fuselage");
                LogMaterial("WingL");
                LogMaterial("Torso");
            }
        }

        static void LogMaterial(string objectName)
        {
            var go = GameObject.Find(objectName);
            if (go == null) { Debug.Log("[MenuSmoke] material " + objectName + " missing"); return; }
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null || renderer.sharedMaterial == null) { Debug.Log("[MenuSmoke] material " + objectName + " none"); return; }
            Color color = renderer.sharedMaterial.HasProperty("_BaseColor")
                ? renderer.sharedMaterial.GetColor("_BaseColor")
                : renderer.sharedMaterial.color;
            Debug.Log("[MenuSmoke] material " + objectName + " = " + color + " shader=" + renderer.sharedMaterial.shader.name);
        }

        [MenuItem("Sora/UI/Smoke Test Main Menu")]
        public static void Run()
        {
            Application.logMessageReceived += OnLog;
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            EditorApplication.isPlaying = true;
            EditorApplication.update += Tick;
        }

        static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            _failed = true;
            Debug.Log("[MenuSmoke] ERROR: " + condition + "\n" + stackTrace);
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            _frames++;
            if (_frames < 8) return;

            EditorApplication.update -= Tick;

            var screen = Object.FindFirstObjectByType<MenuScreen>();
            var canvas = Object.FindFirstObjectByType<Canvas>();
            int children = canvas != null ? canvas.transform.childCount : 0;

            if (screen == null) { _failed = true; Debug.Log("[MenuSmoke] ERROR: no MenuScreen"); }
            if (canvas == null) { _failed = true; Debug.Log("[MenuSmoke] ERROR: no Canvas"); }
            if (children < 10) { _failed = true; Debug.Log("[MenuSmoke] ERROR: canvas children=" + children); }
            if (MenuFonts.Instance == null) { _failed = true; Debug.Log("[MenuSmoke] ERROR: no MenuFonts"); }
            if (MenuSession.PilotCount < 1) { _failed = true; Debug.Log("[MenuSmoke] ERROR: empty roster"); }

            Debug.Log("[MenuSmoke] screen=" + (screen != null) + " canvasChildren=" + children +
                      " fonts=" + (MenuFonts.Instance != null) + " pilots=" + MenuSession.PilotCount);

            EditorApplication.isPlaying = false;
            EditorApplication.Exit(_failed ? 1 : 0);
        }
    }
}
