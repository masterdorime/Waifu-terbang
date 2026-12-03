using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Sora.UI.EditorTools
{
    /// <summary>
    /// Canyon Heat menu scene: tevy hangar, MiG-35, Canti pilot, lighting and dust.
    /// Run with -executeMethod Sora.UI.EditorTools.CanyonHeatSceneBuilder.Build -quit.
    /// </summary>
    public static class CanyonHeatSceneBuilder
    {
        const string HangarPath = "Assets/_Project/UI/Models/TevyHangarFlat.glb";
        const string JetPath = "Assets/_Project/UI/Models/MiG35.glb";
        const string PilotPath = "Assets/_Project/UI/Models/Canti/scene.gltf";
        const string MountainPath = "Assets/_Project/UI/Models/MountainLowPoly.glb";
        const string SkyPath = "Assets/_Project/UI/Art/Sky/goegap_4k.hdr";
        const string BlockoutScenePath = "Assets/_Project/Scenes/CanyonHeatBlockout.unity";
        public const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        static readonly string CaptureDir = Path.Combine(Path.GetTempPath(), "opencode");
        const string ProjectCaptureDir = "docs/mocks";

        [MenuItem("Sora/UI/Build Canyon Heat Blockout")]
        public static void Build() { BuildInto(BlockoutScenePath); }

        /// <summary>
        /// Promotes the Canyon Heat slice to the shipping main menu. Kept as a separate
        /// entry point so the blockout scene stays available as a dev scene.
        /// </summary>
        [MenuItem("Sora/UI/Build Main Menu (Canyon Heat)")]
        public static void BuildMainMenu()
        {
            if (!MenuSceneBuilder.EnsureTmpEssentials())
            {
                Debug.LogError("[CanyonHeat] TMP Essential Resources are missing. MainMenu was not built.");
                return;
            }

            MenuSceneBuilder.EnsureFolders();
            MenuSceneBuilder.EnsureFonts();
            MenuSceneBuilder.EnsureRoster();
            BuildInto(MainMenuScenePath);
        }

        public static bool BuildInto(string scenePath)
        {
            var hangarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HangarPath);
            var jetPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(JetPath);
            var pilotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PilotPath);
            var mountainPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MountainPath);
            if (hangarPrefab == null || jetPrefab == null || pilotPrefab == null)
            {
                // Fail before NewScene so a missing import cannot silently leave a stale menu.
                Debug.LogError("[CanyonHeat] Missing GLB prefabs; " + scenePath + " was not written.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return false;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var hangar = (GameObject)PrefabUtility.InstantiatePrefab(hangarPrefab);
            hangar.name = "Tevy Hangar";
            hangar.transform.position = Vector3.zero;

            var jet = (GameObject)PrefabUtility.InstantiatePrefab(jetPrefab);
            jet.name = "MiG-35";
            var closedGear = FindChild(jet.transform, "MiG-35-LandingClosed_4");
            if (closedGear != null) closedGear.gameObject.SetActive(false);
            FitTo(jet, 18f, false, new Vector3(7f, 0f, 2f), 245f, -90f);

            var pilot = (GameObject)PrefabUtility.InstantiatePrefab(pilotPrefab);
            pilot.name = "Canti";
            FitTo(pilot, 2.2f, true, new Vector3(-1.0f, 0f, -6f), 180f, -90f);

            if (mountainPrefab != null)
            {
                var mountain = (GameObject)PrefabUtility.InstantiatePrefab(mountainPrefab);
                mountain.name = "Canyon Mountain";
                FitTo(mountain, 90f, true, new Vector3(-16f, 0f, 88f), 0f, 0f);
            }

            // Wet apron. The hangar model has no floor mesh.
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Wet Apron";
            floor.transform.position = new Vector3(0f, 0.01f, 0f);
            floor.transform.localScale = new Vector3(8f, 1f, 7f);
            var floorRenderer = floor.GetComponent<MeshRenderer>();
            floorRenderer.sharedMaterial = MakeMaterial("Apron", new Color(0.05f, 0.06f, 0.07f), 0.45f, 0.05f);

            // Desert floor outside the tevy door, under the mountain.
            var sand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sand.name = "Desert Floor";
            sand.transform.position = new Vector3(0f, -0.15f, 105f);
            sand.transform.localScale = new Vector3(300f, 1f, 160f);
            sand.GetComponent<MeshRenderer>().sharedMaterial = MakeMaterial("DesertSand", new Color(0.62f, 0.42f, 0.28f), 0.04f, 0f);

            EnsureSky();

            // Foreground gantry; the UI rail will sit over its left side.
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "Foreground Gantry";
            beam.transform.position = new Vector3(-8f, 4.5f, -13f);
            beam.transform.localScale = new Vector3(1.2f, 9f, 1.2f);
            beam.GetComponent<MeshRenderer>().sharedMaterial = MakeMaterial("Gantry", new Color(0.06f, 0.07f, 0.08f), 0.25f, 0.1f);
            Object.DestroyImmediate(beam.GetComponent<Collider>());

            // Lighting: sun through the door plus interior fill.
            var sunGo = new GameObject("Sun");
            sunGo.transform.rotation = Quaternion.Euler(22f, 200f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.9f, 0.76f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;

            var fillGo = new GameObject("Interior Fill");
            fillGo.transform.position = new Vector3(0f, 12f, 8f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.62f, 0.72f, 0.88f);
            fill.intensity = 2f;
            fill.range = 40f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.18f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.16f, 0.17f, 0.20f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 25f;
            RenderSettings.fogEndDistance = 95f;

            // Cool fill from the camera side so the jet front is not crushed.
            var fillSunGo = new GameObject("Fill Sun");
            fillSunGo.transform.rotation = Quaternion.Euler(16f, 20f, 0f);
            var fillSun = fillSunGo.AddComponent<Light>();
            fillSun.type = LightType.Directional;
            fillSun.color = new Color(0.58f, 0.68f, 0.84f);
            fillSun.intensity = 0.75f;
            fillSun.shadows = LightShadows.None;

            AddPoint("High Bay A", new Vector3(-14f, 14f, 18f), new Color(1f, 0.86f, 0.72f), 4f, 32f);
            AddPoint("High Bay B", new Vector3(14f, 14f, 18f), new Color(1f, 0.86f, 0.72f), 4f, 32f);
            AddPoint("High Bay C", new Vector3(0f, 14f, 4f), new Color(0.62f, 0.75f, 1f), 3f, 30f);
            AddPoint("Jet Fill", new Vector3(4f, 7f, -5f), new Color(1f, 0.94f, 0.88f), 2f, 22f);
            AddPoint("Jet Key", new Vector3(1f, 4f, -4f), new Color(1f, 0.97f, 0.92f), 4f, 18f);
            AddPoint("Jet Rim", new Vector3(4f, 6f, 22f), new Color(0.72f, 0.82f, 1f), 8f, 30f);

            AddDust();

            var probeGo = new GameObject("Reflection Probe");
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.EveryFrame;
            probe.size = new Vector3(70f, 25f, 55f);
            probe.resolution = 256;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(0.03f, 0.035f, 0.04f);
            probe.cullingMask = ~0;
            var camGo = new GameObject("Canyon Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 250f;
            camGo.transform.position = new Vector3(0f, 1.7f, -16f);
            camGo.transform.LookAt(new Vector3(2f, 3.0f, 4f));
            camGo.AddComponent<AudioListener>();

            var cameraData = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = false;
            cameraData.volumeLayerMask = 0;

            var canvasGo = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<CanyonHeatScreen>();

            Directory.CreateDirectory(Application.dataPath + "/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[CanyonHeat] Scene built: " + scenePath);
            return true;
        }

        /// <summary>
        /// Headless check that the promoted main menu actually contains the Canyon Heat
        /// shell. Run with -executeMethod ...VerifyMainMenu -quit; exits non-zero on failure.
        /// </summary>
        [MenuItem("Sora/UI/Verify Main Menu")]
        public static void VerifyMainMenu()
        {
            string failure = CheckMainMenu();
            if (failure != null)
            {
                Debug.LogError("[CanyonHeat] Main menu verification failed: " + failure);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            Debug.Log("[CanyonHeat] Main menu verified: " + MainMenuScenePath);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        public static string CheckMainMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath) == null)
                return "scene asset missing";

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return "cancelled by user";

            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

            var screen = Object.FindFirstObjectByType<CanyonHeatScreen>(FindObjectsInactive.Include);
            if (screen == null) return "CanyonHeatScreen missing";

            if (Object.FindFirstObjectByType<MainMenuScreen>(FindObjectsInactive.Include) != null)
                return "stale MainMenuScreen still in scene";

            if (Camera.main == null) return "no main camera";

            var canvas = screen.GetComponent<Canvas>();
            if (canvas == null) return "screen has no canvas";
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) return "canvas is not screen-space overlay";

            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) return "no canvas scaler";
            if (scaler.referenceResolution != new Vector2(1920f, 1080f)) return "canvas is not 1920x1080 reference";

            var scenes = UnityEditor.EditorBuildSettings.scenes;
            if (scenes.Length == 0) return "build settings are empty";
            var first = scenes[0];
            string guid = AssetDatabase.AssetPathToGUID(MainMenuScenePath);
            if (!first.enabled) return "first build scene is disabled";
            if (first.path != MainMenuScenePath) return "MainMenu is not the first build scene";
            if (!string.Equals(first.guid.ToString(), guid, System.StringComparison.OrdinalIgnoreCase))
                return "build settings GUID is stale";

            return null;
        }

        [MenuItem("Sora/UI/Capture Canyon Heat Blockout")]
        public static void Capture() => CaptureScene(BlockoutScenePath, "canyon-menu-");

        [MenuItem("Sora/UI/Capture Main Menu")]
        public static void CaptureMainMenu() => CaptureScene(MainMenuScenePath, "mainmenu-");

        static void CaptureScene(string scenePath, string prefix)
        {
            EditorSceneManager.OpenScene(scenePath);
            var cam = Camera.main;
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var screen = Object.FindFirstObjectByType<CanyonHeatScreen>();
            if (cam == null || canvas == null)
            {
                Debug.LogError("[CanyonHeat] Missing camera or canvas.");
                return;
            }

            if (screen != null) screen.BuildForTest();

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null) scaler.enabled = false;

            CaptureSize(cam, canvas, 1280, 720, 1280f / 1920f, prefix + "720.png");
            CaptureSize(cam, canvas, 1920, 1080, 1f, prefix + "1080.png");

            // BuildForTest leaves a runtime-built UI hierarchy in a production scene.
            // Drop it rather than letting a later manual save bake it in.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static string ProjectCapturePath(string fileName)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../" + ProjectCaptureDir));
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, fileName);
        }

        static void CaptureSize(Camera cam, Canvas canvas, int width, int height, float scale, string fileName)
        {
            Directory.CreateDirectory(CaptureDir);
            canvas.scaleFactor = scale;
            Canvas.ForceUpdateCanvases();
            foreach (var text in canvas.GetComponentsInChildren<TMP_Text>(true))
                text.ForceMeshUpdate();
            Canvas.ForceUpdateCanvases();

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.aspect = width / (float)height;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(CaptureDir, fileName), png);
            File.WriteAllBytes(ProjectCapturePath(fileName), png);

            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log("[CanyonHeat] Wrote " + Path.Combine(CaptureDir, fileName));
            Debug.Log("[CanyonHeat] Copied to " + ProjectCapturePath(fileName));
        }

        static void EnsureSky()
        {
            var importer = AssetImporter.GetAtPath(SkyPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
            }

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SkyPath);
            var shader = Shader.Find("Skybox/Panoramic") ?? Shader.Find("Skybox/Procedural");
            if (tex == null || shader == null)
            {
                Debug.LogWarning("[CanyonHeat] Sky asset or shader missing.");
                return;
            }

            string dir = "Assets/_Project/UI/Materials";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Project/UI", "Materials");
            string path = dir + "/MenuSky.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = "MenuSky" };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_Mapping", 1f);
            mat.SetFloat("_ImageType", 0f);
            mat.SetFloat("_Exposure", 0.75f);
            mat.SetFloat("_Rotation", 0f);
            EditorUtility.SetDirty(mat);
            RenderSettings.skybox = mat;
        }

        static Bounds GetBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        static void FitTo(GameObject go, float targetSize, bool useHeight, Vector3 center, float yaw, float pitch = 0f)
        {
            go.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            go.transform.localScale = Vector3.one;
            var bounds = GetBounds(go);
            float size = useHeight ? bounds.size.y : Mathf.Max(bounds.size.x, bounds.size.z);
            if (size <= 0.001f) return;

            go.transform.localScale = Vector3.one * (targetSize / size);
            bounds = GetBounds(go);
            go.transform.position = new Vector3(
                center.x - bounds.center.x,
                center.y - bounds.min.y,
                center.z - bounds.center.z);
        }

        static void AddDust()
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false)
            {
                name = "DustDot",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[32 * 32];
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x - 15.5f) / 15.5f;
                    float dy = (y - 15.5f) / 15.5f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * 32 + x] = new Color32(255, 255, 255, (byte)(d * d * 255));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                         ?? Shader.Find("Sprites/Default")
                         ?? Shader.Find("Particles/Standard Unlit");
            var mat = new Material(shader) { name = "DustParticles" };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.75f, 0.78f, 0.82f, 0.20f));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.75f, 0.78f, 0.82f, 0.20f));
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3000;

            var go = new GameObject("Dust");
            go.transform.position = new Vector3(0f, 6f, 6f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.duration = 10f;
            main.startLifetime = 14f;
            main.startSpeed = 0.05f;
            main.startSize = 0.04f;
            main.maxParticles = 220;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.75f, 0.78f, 0.82f, 0.18f);

            var emission = ps.emission;
            emission.rateOverTime = 16f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 8f, 34f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = mat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
        }

        static Sprite EnsureSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Transform FindChild(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChild(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        static void AddPoint(string name, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.Soft;
        }

        static void AddLamp(string name, Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = new Vector3(1.8f, 0.35f, 0.7f);
            go.GetComponent<MeshRenderer>().sharedMaterial = MakeUnlit(name + " Lens", new Color(1f, 0.9f, 0.7f));
            Object.DestroyImmediate(go.GetComponent<Collider>());
            AddPoint(name + " Light", position + Vector3.down * 0.6f, new Color(1f, 0.86f, 0.68f), 12f, 30f);
        }
        static void Mesa(string name, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = MakeUnlit(name, color);
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        static Material MakeUnlitGradient(string name, Color top, Color bottom)
        {
            const int Steps = 64;
            var tex = new Texture2D(1, Steps, TextureFormat.RGBA32, false)
            {
                name = name + "Texture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[Steps];
            for (int i = 0; i < Steps; i++)
            {
                var c = Color.Lerp(bottom, top, i / (float)(Steps - 1));
                pixels[i] = c;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            return mat;
        }

        static Material MakeMaterial(string name, Color color, float smoothness, float metallic)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color.linear);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color.linear);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        static Material MakeUnlit(string name, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color.linear);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color.linear);
            return mat;
        }
    }
}
