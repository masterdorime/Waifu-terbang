using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Sora.UI.EditorTools
{
    /// <summary>
    /// Builds the menu scenes headlessly so scene YAML never has to be hand-merged:
    ///   Unity.exe -batchmode -nographics -projectPath Game -executeMethod Sora.UI.EditorTools.MenuSceneBuilder.BuildAll -quit
    /// The scene contains only a camera, a diorama component and a canvas; layout is code.
    /// </summary>
    public static class MenuSceneBuilder
    {
        const string ScenesDir = "Assets/_Project/Scenes";
        const string UiDir = "Assets/_Project/UI";
        const string FontsDir = UiDir + "/Fonts";
        const string DataDir = UiDir + "/Resources";
        const string MainMenuPath = CanyonHeatSceneBuilder.MainMenuScenePath;
        const string GameModeSelectPath = ScenesDir + "/GameModeSelect.unity";
        const string PauseMenuPath = ScenesDir + "/PauseMenu.unity";
        const string CharacterSelectPath = ScenesDir + "/CharacterSelect.unity";
        const string GaragePath = ScenesDir + "/Garage.unity";
        const string ResultsPath = ScenesDir + "/Results.unity";

        [MenuItem("Sora/Build/UI Menu Scenes")]
        public static void BuildAll()
        {
            if (!EnsureTmpEssentials())
            {
                Debug.LogError("[Sora] TMP Essential Resources are missing. Menu scenes were not built.");
                return;
            }

            EnsureFolders();
            EnsureFonts();
            EnsureRoster();
            BuildMainMenu();
            BuildGameModeSelect();
            BuildPauseMenu();
            BuildCharacterSelect();
            BuildGarage();
            BuildResults();
            RebuildBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Sora] Menu scenes built.");
        }

        [MenuItem("Sora/Build/UI Game Mode Select Only")]
        public static void BuildGameModeSelectOnly()
        {
            if (!EnsureTmpEssentials())
            {
                Debug.LogError("[Sora] TMP Essential Resources are missing. GameModeSelect was not built.");
                return;
            }
            EnsureFolders();
            EnsureFonts();
            EnsureRoster();
            BuildGameModeSelect();
            RebuildBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Sora] GameModeSelect built.");
        }

        [MenuItem("Sora/Build/UI Character Select Only")]
        public static void BuildCharacterSelectOnly()
        {
            if (!EnsureTmpEssentials())
            {
                Debug.LogError("[Sora] TMP Essential Resources are missing. CharacterSelect was not built.");
                return;
            }
            EnsureFolders();
            EnsureFonts();
            EnsureRoster();
            BuildCharacterSelect();
            RebuildBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Sora] CharacterSelect built.");
        }

        [MenuItem("Sora/Build/UI Results Only")]
        public static void BuildResultsOnly()
        {
            if (!EnsureTmpEssentials())
            {
                Debug.LogError("[Sora] TMP Essential Resources are missing. Results was not built.");
                return;
            }
            EnsureFolders();
            EnsureFonts();
            EnsureRoster();
            BuildResults();
            RebuildBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Sora] Results built.");
        }

        [MenuItem("Sora/Build/UI Pause Menu Only")]
        public static void BuildPauseMenuOnly()
        {
            if (!EnsureTmpEssentials())
            {
                Debug.LogError("[Sora] TMP Essential Resources are missing. PauseMenu was not built.");
                return;
            }
            EnsureFolders();
            EnsureFonts();
            EnsureRoster();
            BuildPauseMenu();
            RebuildBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Sora] PauseMenu built.");
        }

        [MenuItem("Sora/Build/UI Main Menu Only")]
        public static void BuildMainMenuOnly()
        {
            if (!EnsureTmpEssentials())
            {
                Debug.LogError("[Sora] TMP Essential Resources are missing. MainMenu was not built.");
                return;
            }
            EnsureFolders();
            EnsureFonts();
            EnsureRoster();
            BuildMainMenu();
            BuildGameModeSelect();
            BuildPauseMenu();
            BuildCharacterSelect();
            BuildGarage();
            BuildResults();
            RebuildBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static bool EnsureTmpEssentials()
        {
            string settingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>(settingsPath) != null)
                return true;

            Debug.Log("[Sora] Importing TMP Essential Resources...");
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            return AssetDatabase.LoadAssetAtPath<TMP_Settings>(settingsPath) != null;
        }

        public static void EnsureFolders()
        {
            EnsureFolder("Assets/_Project");
            EnsureFolder(UiDir);
            EnsureFolder(FontsDir);
            EnsureFolder(DataDir);
            EnsureFolder(ScenesDir);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent, leaf);
        }

        public static void EnsureFonts()
        {
            var display = MakeFont(FontsDir + "/HarmonyOS_Sans_Black.ttf", FontsDir + "/HarmonyOSBlack SDF.asset");
            var displaySemi = MakeFont(FontsDir + "/HarmonyOS_Sans_Bold.ttf", FontsDir + "/HarmonyOSBold SDF.asset");
            var body = MakeFont(FontsDir + "/HarmonyOS_Sans_Regular.ttf", FontsDir + "/HarmonyOSRegular SDF.asset");
            var bodyMedium = MakeFont(FontsDir + "/HarmonyOS_Sans_Medium.ttf", FontsDir + "/HarmonyOSMedium SDF.asset");
            var bodySemi = displaySemi;
            var mono = MakeFont(FontsDir + "/Iosevka-Regular-Subset.ttf", FontsDir + "/IosevkaRegular SDF.asset");
            var displayCondensed = MakeFont(FontsDir + "/HarmonyOS_Sans_Condensed_Black_Italic.ttf",
                FontsDir + "/HarmonyOSCondensedBlackItalic SDF.asset");
            var displayCondensedSemi = MakeFont(FontsDir + "/HarmonyOS_Sans_Condensed_Bold_Italic.ttf",
                FontsDir + "/HarmonyOSCondensedBoldItalic SDF.asset");
            var labelCondensed = MakeFont(FontsDir + "/HarmonyOS_Sans_Condensed_Medium_Italic.ttf",
                FontsDir + "/HarmonyOSCondensedMediumItalic SDF.asset");

            string path = DataDir + "/MenuFonts.asset";
            var fonts = AssetDatabase.LoadAssetAtPath<MenuFonts>(path);
            if (fonts == null)
            {
                fonts = ScriptableObject.CreateInstance<MenuFonts>();
                AssetDatabase.CreateAsset(fonts, path);
            }

            fonts.display = display;
            fonts.displaySemi = displaySemi;
            fonts.body = body;
            fonts.bodyMedium = bodyMedium;
            fonts.bodySemi = bodySemi;
            fonts.mono = mono;
            fonts.displayCondensed = displayCondensed;
            fonts.displayCondensedSemi = displayCondensedSemi;
            fonts.labelCondensed = labelCondensed;
            EditorUtility.SetDirty(fonts);
        }

        static TMP_FontAsset MakeFont(string ttfPath, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                Debug.LogError("[Sora] Missing font file: " + ttfPath);
                return null;
            }

            var fontAsset = TMP_FontAsset.CreateFontAsset(
                font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);

            fontAsset.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(fontAsset, assetPath);

            var atlas = fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0
                ? fontAsset.atlasTextures[0]
                : null;
            if (atlas != null)
            {
                atlas.name = fontAsset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(atlas, fontAsset);
            }

            if (fontAsset.material != null)
            {
                fontAsset.material.name = fontAsset.name + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            return fontAsset;
        }

        public static void EnsureRoster()
        {
            string path = DataDir + "/Roster.asset";

            // Placeholder content is code-authored; rebuild it so it cannot drift from RosterFactory.
            if (AssetDatabase.LoadAssetAtPath<RosterDefinition>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var roster = RosterFactory.CreateDefault();
            AssetDatabase.CreateAsset(roster, path);
        }

        // The main menu is the Canyon Heat showroom, not the older editorial rail.
        // Routing it here keeps BuildAll from regressing the promoted scene.
        static void BuildMainMenu() { CanyonHeatSceneBuilder.BuildInto(MainMenuPath); }

        static void BuildGameModeSelect() =>
            BuildOverlayScene<GameModeScreen>(GameModeSelectPath);

        static void BuildPauseMenu() =>
            BuildOverlayScene<PauseScreen>(PauseMenuPath);

        static void BuildOverlayScene<T>(string scenePath) where T : MenuScreen
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("MenuCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = MenuTheme.Solid(MenuTheme.A1);
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            camGo.AddComponent<AudioListener>();

            var canvasGo = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<T>();

            Directory.CreateDirectory(Application.dataPath + "/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        static void BuildCharacterSelect() =>
            BuildOverlayScene<CharacterSelectScreen>(CharacterSelectPath);

        static void BuildGarage() =>
            BuildScene<GarageScreen>(GaragePath, MenuBackdrop.BackdropMode.Hangar);

        static void BuildResults() =>
            BuildOverlayScene<ResultsScreen>(ResultsPath);

        static void BuildScene<T>(string scenePath, MenuBackdrop.BackdropMode mode) where T : MenuScreen
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("MenuCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = MenuTheme.Solid(MenuTheme.G3);
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 400f;
            camGo.AddComponent<AudioListener>();

            var dioramaGo = new GameObject("Diorama");
            var backdrop = dioramaGo.AddComponent<MenuBackdrop>();
            backdrop.mode = mode;
            backdrop.cam = cam;

            var canvasGo = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var screen = canvasGo.AddComponent<T>();
            screen.backdrop = backdrop;

            Directory.CreateDirectory(Application.dataPath + "/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        static void RebuildBuildSettings()
        {
            var menuScenes = new[]
            {
                MainMenuPath,
                GameModeSelectPath,
                CharacterSelectPath,
                GaragePath,
                ResultsPath,
                PauseMenuPath
            };

            var scenes = new List<EditorBuildSettingsScene>();
            foreach (var path in menuScenes)
                scenes.Add(new EditorBuildSettingsScene(path, true));

            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (System.Array.IndexOf(menuScenes, existing.path) >= 0) continue;
                scenes.Add(existing);
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
