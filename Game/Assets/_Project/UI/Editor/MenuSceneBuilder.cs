using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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
        const string SettingsPath = ScenesDir + "/Settings.unity";
        const string MusicPath = ScenesDir + "/Music.unity";
        const string PilotModelPath = "Assets/_Project/UI/Models/AnimeGirl/AnimeGirlKawaii.fbx";
        const string PilotTextureDir = "Assets/_Project/UI/Models/AnimeGirl/Textures";
        const string PilotMaterialDir = "Assets/_Project/UI/Models/AnimeGirl/Materials";
        const string PilotPortraitMaterialPath = PilotMaterialDir + "/PilotPortraitUnlit.mat";
        const string PilotTexturePath = UiDir + "/RenderTextures/PilotStageRT.renderTexture";
        const string PilotPortraitPath = UiDir + "/Resources/PilotPortrait.png";
        const int PilotTextureWidth = 696;
        const int PilotTextureHeight = 1320;
        const float PilotHeight = 1.72f;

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
            BuildSettings();
            BuildMusic();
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

        [MenuItem("Sora/Build/Rebuild Pilot Portrait")]
        public static void RebuildPilotPortrait()
        {
            EditorSceneManager.OpenScene(CharacterSelectPath);
            var controller = UnityEngine.Object.FindFirstObjectByType<PilotStageController>();
            if (controller == null)
            {
                Debug.LogError("[Sora] PilotStageController missing from CharacterSelect.");
                return;
            }

            controller.SetArmPose(false);
            BuildPilotPortrait(controller);
            controller.SetVisible(false);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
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

        [MenuItem("Sora/Build/UI Settings Only")]
        public static void BuildSettingsOnly()
        {
            if (!EnsureTmpEssentials())
            {
                Debug.LogError("[Sora] TMP Essential Resources are missing. Settings was not built.");
                return;
            }
            EnsureFolders();
            EnsureFonts();
            BuildSettings();
            RebuildBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Sora] Settings built.");
        }

        [MenuItem("Sora/Build/UI Local Music Only")]
        public static void BuildMusicOnly()
        {
            if (!EnsureTmpEssentials())
            {
                Debug.LogError("[Sora] TMP Essential Resources are missing. Music was not built.");
                return;
            }
            EnsureFolders();
            EnsureFonts();
            BuildMusic();
            RebuildBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Sora] Local Music built.");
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
            BuildSettings();
            BuildMusic();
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

        static void BuildOverlayScene<T>(string scenePath, Action beforeSave = null) where T : MenuScreen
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

            beforeSave?.Invoke();

            Directory.CreateDirectory(Application.dataPath + "/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        static void BuildCharacterSelect() =>
            BuildOverlayScene<CharacterSelectScreen>(CharacterSelectPath, () => BuildPilotStage());

        /// <summary>
        /// The 3D portrait lives on its own layer and render texture so the overlay
        /// canvas can keep its flat printed look. The main camera excludes the layer;
        /// only the stage camera sees the model.
        /// </summary>
        static void BuildPilotStage(bool bakePortrait = true, bool frontFill = false,
            Material portraitMaterial = null, bool applyArmPose = false)
        {
            EnsureFolder(UiDir + "/RenderTextures");
            EnsureFolder(PilotMaterialDir);

            AssetDatabase.ImportAsset(PilotModelPath, ImportAssetOptions.ForceSynchronousImport);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PilotModelPath);
            if (prefab == null)
            {
                Debug.LogError("[Sora] Pilot model missing at " + PilotModelPath +
                               "; CharacterSelect keeps the 2D fallback.");
                return;
            }

            var mainCamera = Camera.main;
            if (mainCamera != null)
                mainCamera.cullingMask &= ~(1 << PilotStageController.PilotLayer);

            var target = EnsurePilotRenderTexture();
            var stage = new GameObject("PilotStage");
            var controller = stage.AddComponent<PilotStageController>();

            var content = new GameObject("PilotFigure");
            content.transform.SetParent(stage.transform, false);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.name = "AnimeGirl";
            model.transform.SetParent(content.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            NormalizePilotModel(model, PilotHeight);
            SetLayerRecursive(model, PilotStageController.PilotLayer);

            var bodyTexture = LoadPilotTexture(PilotTextureDir + "/Body.png");
            var hairTexture = LoadPilotTexture(PilotTextureDir + "/HairAkari.png") ??
                              LoadPilotTexture(PilotTextureDir + "/Hair.png");
            var clothesTexture = LoadPilotTexture(PilotTextureDir + "/ClothesAkari.png") ??
                                 LoadPilotTexture(PilotTextureDir + "/Clothes.png");

            var body = EnsurePilotMaterial("PilotBody", bodyTexture, false, Color.white);
            var hair = EnsurePilotMaterial("PilotHair", hairTexture, true, Color.white);
            var clothes = EnsurePilotMaterial("PilotClothes", clothesTexture, false, Color.white);
            var shirt = EnsurePilotMaterial("PilotShirt", clothesTexture, false,
                new Color(0.88f, 0.89f, 0.92f));
            var shorts = EnsurePilotMaterial("PilotShorts", clothesTexture, false,
                new Color(0.025f, 0.030f, 0.040f));
            var shoes = EnsurePilotMaterial("PilotShoes", clothesTexture, false,
                new Color(0.035f, 0.040f, 0.050f));
            var bag = EnsurePilotMaterial("PilotBag", clothesTexture, false,
                new Color(0.35f, 0.07f, 0.10f));
            ApplyPilotMaterials(model, body, hair, clothes, shirt, shorts, shoes, bag);

            var cameraGo = new GameObject("PilotStageCamera");
            cameraGo.transform.SetParent(stage.transform, false);
            cameraGo.transform.localPosition = new Vector3(0.36f, 0.98f, 3.55f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.90f, 0f));

            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = MenuTheme.Solid(MenuTheme.A1);
            camera.cullingMask = 1 << PilotStageController.PilotLayer;
            camera.targetTexture = target;
            camera.fieldOfView = 30f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 20f;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera.useOcclusionCulling = false;
            camera.depth = -10f;
            camera.aspect = PilotTextureWidth / (float)PilotTextureHeight;

            var data = cameraGo.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderType = CameraRenderType.Base;
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.antialiasing = AntialiasingMode.None;
            data.requiresDepthTexture = false;
            data.requiresColorTexture = false;

            var lights = new GameObject("PilotLights");
            lights.transform.SetParent(stage.transform, false);
            var key = MakePilotLight(lights.transform, "Key", new Vector3(12f, 160f, 0f), 0.50f,
                new Color(1f, 0.96f, 0.92f));
            key.shadows = LightShadows.None;
            MakePilotLight(lights.transform, "Fill", new Vector3(8f, 205f, 0f), 0.40f,
                new Color(0.70f, 0.82f, 1f));
            MakePilotPointLight(lights.transform, "Rim", new Vector3(-1.3f, 1.6f, -1.5f), 0.80f,
                5f, new Color(0.65f, 0.78f, 1f));
            if (frontFill)
            {
                MakePilotPointLight(lights.transform, "Front", new Vector3(0f, 1.4f, 2.8f),
                    1.10f, 8f, new Color(1f, 0.97f, 0.92f));
                MakePilotLight(lights.transform, "FrontKey", new Vector3(16f, 180f, 0f),
                    0.85f, new Color(1f, 0.98f, 0.94f));
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.008f, 0.009f, 0.012f);
            RenderSettings.fog = false;

            controller.Configure(camera, content, model, target);
            if (portraitMaterial != null) controller.SetPortraitMaterial(portraitMaterial);
            EditorUtility.SetDirty(controller);

            if (bakePortrait) BuildPilotPortrait(controller);
            controller.SetArmPose(applyArmPose);
            controller.SetVisible(false);

            Debug.Log("[Sora] Pilot stage built: model=" + PilotModelPath +
                      " texture=" + PilotTextureWidth + "x" + PilotTextureHeight);
        }

        static void BuildPilotPortrait(PilotStageController controller)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Debug.LogWarning("[Sora] Skipping pilot portrait bake without a graphics device.");
                return;
            }

            EnsureFolder(UiDir + "/Resources");

            const int columns = 4;
            const int rows = 2;
            const int frameWidth = 696;
            const int frameHeight = 1320;
            const int idleFrames = 6;

            var sheet = new Texture2D(columns * frameWidth, rows * frameHeight,
                TextureFormat.RGBA32, false)
            {
                name = "PilotPortrait",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // The first render after instantiating the model can still be running
            // with cold material/texture state. Warm the pipeline into cell zero,
            // then overwrite it with the real first frame below.
            controller.BakeFrame(sheet, 0, 0, frameWidth, frameHeight, 0f, 0f);

            for (int i = 0; i < idleFrames; i++)
                controller.BakeFrame(sheet, i % columns, i / columns, frameWidth, frameHeight,
                    i * 0.35f, 0f);

            // Two blink cells live after the six idle cells.
            controller.BakeFrame(sheet, 6 % columns, 6 / columns, frameWidth, frameHeight,
                1.0f, 1f);
            controller.BakeFrame(sheet, 7 % columns, 7 / columns, frameWidth, frameHeight,
                1.0f, 0.5f);

            sheet.Apply(false, false);

            File.WriteAllBytes(PilotPortraitPath, sheet.EncodeToPNG());
            AssetDatabase.ImportAsset(PilotPortraitPath, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(PilotPortraitPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 4096;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            Debug.Log("[Sora] Pilot portrait sheet built: " + sheet.width + "x" + sheet.height);
        }

        static RenderTexture EnsurePilotRenderTexture()
        {
            var target = AssetDatabase.LoadAssetAtPath<RenderTexture>(PilotTexturePath);

            // The UI samples this texture with an sRGB shader. A linear target would
            // be lifted a second time by the canvas and read as a washed-out model.
            if (target != null && !target.sRGB)
            {
                AssetDatabase.DeleteAsset(PilotTexturePath);
                target = null;
            }

            if (target == null)
            {
                target = new RenderTexture(PilotTextureWidth, PilotTextureHeight, 24,
                    RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                AssetDatabase.CreateAsset(target, PilotTexturePath);
            }
            else if (target.IsCreated())
            {
                target.Release();
            }

            target.name = "PilotStageRT";
            target.width = PilotTextureWidth;
            target.height = PilotTextureHeight;
            target.depth = 24;
            target.format = RenderTextureFormat.ARGB32;
            target.antiAliasing = 4;
            target.filterMode = FilterMode.Bilinear;
            target.wrapMode = TextureWrapMode.Clamp;
            target.useMipMap = false;
            target.autoGenerateMips = false;
            target.enableRandomWrite = false;
            target.Create();
            EditorUtility.SetDirty(target);
            return target;
        }

        static Texture2D LoadPilotTexture(string path)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null && File.Exists(path))
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            if (texture == null) Debug.LogWarning("[Sora] Missing pilot texture: " + path);
            return texture;
        }

        static Material EnsurePilotMaterial(string name, Texture2D texture, bool doubleSided,
            Color tint)
        {
            string path = PilotMaterialDir + "/" + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("[Sora] URP Lit shader not found.");
                return null;
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            material.name = name;
            if (texture != null) material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.04f);
            material.SetFloat("_Cull", doubleSided ? 0f : 2f);
            material.SetFloat("_AlphaClip", 0f);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 1f);
            material.renderQueue = (int)RenderQueue.Geometry;
            material.enableInstancing = true;
            material.doubleSidedGI = doubleSided;
            EditorUtility.SetDirty(material);
            return material;
        }

        static void ApplyPilotMaterials(GameObject model, Material body, Material hair,
            Material clothes, Material shirt, Material shorts, Material shoes, Material bag)
        {
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var source = renderer.sharedMaterials;
                var assigned = new Material[source.Length];
                for (int i = 0; i < source.Length; i++)
                {
                    string sourceName = source[i] != null ? source[i].name : string.Empty;
                    Material material = body;

                    if (sourceName.IndexOf("hair", StringComparison.OrdinalIgnoreCase) >= 0)
                        material = hair;
                    else if (renderer.name == "T-Shirt")
                        material = shirt;
                    else if (renderer.name == "Jean shorts")
                        material = shorts;
                    else if (renderer.name == "Low-heeled mules")
                        material = shoes;
                    else if (renderer.name == "Shoulder Bag")
                        material = bag;
                    else if (sourceName.IndexOf("cloth", StringComparison.OrdinalIgnoreCase) >= 0)
                        material = clothes;

                    assigned[i] = material != null ? material : body;
                }
                renderer.sharedMaterials = assigned;
            }
        }

        static void NormalizePilotModel(GameObject model, float height)
        {
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            if (bounds.size.y <= 0.001f) return;

            float scale = height / bounds.size.y;
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = new Vector3(
                -bounds.center.x * scale,
                -bounds.min.y * scale,
                -bounds.center.z * scale);
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            foreach (var transform in go.GetComponentsInChildren<Transform>(true))
                transform.gameObject.layer = layer;
        }

        static Light MakePilotLight(Transform parent, string name, Vector3 euler, float intensity,
            Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(euler);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            light.cullingMask = 1 << PilotStageController.PilotLayer;
            return light;
        }

        static void MakePilotPointLight(Transform parent, string name, Vector3 position,
            float intensity, float range, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            light.cullingMask = 1 << PilotStageController.PilotLayer;
        }

        static void BuildGarage() =>
            BuildScene<GarageScreen>(GaragePath, MenuBackdrop.BackdropMode.Hangar);

        static void BuildSettings() =>
            BuildOverlayScene<SettingsScreen>(SettingsPath);

        static void BuildMusic() =>
            BuildOverlayScene<MusicScreen>(MusicPath);

        static void BuildResults() =>
            BuildOverlayScene<ResultsScreen>(ResultsPath, BuildResultsPilotStage);

        static void BuildResultsPilotStage()
        {
            BuildPilotStage(false, true, EnsurePilotPortraitMaterial(), true);
            RenderSettings.ambientLight = new Color(0.9f, 0.9f, 0.92f);
        }

        static Material EnsurePilotPortraitMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                Debug.LogError("[Sora] URP Unlit shader not found for the pilot portrait.");
                return null;
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(PilotPortraitMaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, PilotPortraitMaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Cull", 0f);
            material.SetFloat("_AlphaClip", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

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
            const string BrazilPath = "Assets/_Project/Scenes/Brazil.unity";
            var menuScenes = new List<string>
            {
                MainMenuPath,
                GameModeSelectPath,
                CharacterSelectPath,
                GaragePath,
                ResultsPath,
                SettingsPath,
                MusicPath,
                PauseMenuPath
            };

            // The UI branch does not carry the gameplay Brazil scene. When this
            // branch is merged into the gameplay project, include it automatically
            // so Time Trial can route to Brazil.
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BrazilPath) != null &&
                !menuScenes.Contains(BrazilPath))
                menuScenes.Add(BrazilPath);

            var scenes = new List<EditorBuildSettingsScene>();
            foreach (var path in menuScenes)
                scenes.Add(new EditorBuildSettingsScene(path, true));

            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (menuScenes.Contains(existing.path)) continue;
                scenes.Add(existing);
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
