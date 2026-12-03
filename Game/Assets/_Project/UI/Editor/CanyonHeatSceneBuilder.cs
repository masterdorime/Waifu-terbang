using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Sora.UI.EditorTools
{
    /// <summary>
    /// Blockout for the high-fidelity Canyon Heat menu.
    /// Imports the Innerscene hangar + F-15 GLBs and frames the shot.
    /// Run with -executeMethod Sora.UI.EditorTools.CanyonHeatSceneBuilder.Build -quit.
    /// </summary>
    public static class CanyonHeatSceneBuilder
    {
        const string HangarPath = "Assets/_Project/UI/Models/AircraftHangar.glb";
        const string JetPath = "Assets/_Project/UI/Models/F15Eagle.glb";
        const string ScenePath = "Assets/_Project/Scenes/CanyonHeatBlockout.unity";
        const string CapturePath = "C:/Users/TRISTAN/AppData/Local/Temp/opencode/canyon-blockout.png";

        [MenuItem("Sora/UI/Build Canyon Heat Blockout")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var hangarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HangarPath);
            var jetPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(JetPath);
            if (hangarPrefab == null || jetPrefab == null)
            {
                Debug.LogError("[CanyonHeat] Missing GLB prefabs.");
                return;
            }

            var hangar = (GameObject)PrefabUtility.InstantiatePrefab(hangarPrefab);
            hangar.name = "Hangar";
            hangar.transform.position = Vector3.zero;
            var doorLeaves = FindChild(hangar.transform, "Door leaves");
            if (doorLeaves != null) doorLeaves.gameObject.SetActive(false);

            var jet = (GameObject)PrefabUtility.InstantiatePrefab(jetPrefab);
            jet.name = "F15 Eagle";
            jet.transform.position = new Vector3(7f, 0f, 2f);
            jet.transform.rotation = Quaternion.Euler(0f, 245f, 0f);

            // Wet apron. The hangar model has no floor mesh.
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Wet Apron";
            floor.transform.position = new Vector3(0f, 0.01f, 0f);
            floor.transform.localScale = new Vector3(8f, 1f, 7f);
            var floorRenderer = floor.GetComponent<MeshRenderer>();
            floorRenderer.sharedMaterial = MakeMaterial("Apron", new Color(0.08f, 0.09f, 0.10f), 0.55f, 0.05f);

            // Bright desert opening beyond the hangar door.
            var backdrop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backdrop.name = "Bay Opening";
            backdrop.transform.position = new Vector3(0f, 18f, 50f);
            backdrop.transform.localScale = new Vector3(120f, 50f, 0.2f);
            var backdropRenderer = backdrop.GetComponent<MeshRenderer>();
            backdropRenderer.sharedMaterial = MakeUnlit("BayHaze", new Color(0.94f, 0.84f, 0.72f));

            var sand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sand.name = "Desert Floor";
            sand.transform.position = new Vector3(0f, -0.4f, 44f);
            sand.transform.localScale = new Vector3(180f, 1f, 60f);
            sand.GetComponent<MeshRenderer>().sharedMaterial = MakeUnlit("DesertSand", new Color(0.71f, 0.48f, 0.33f));

            Mesa("Mesa West", new Vector3(-28f, 7f, 38f), new Vector3(18f, 14f, 8f), new Color(0.43f, 0.23f, 0.19f));
            Mesa("Mesa Centre", new Vector3(6f, 10f, 40f), new Vector3(22f, 20f, 9f), new Color(0.35f, 0.20f, 0.17f));
            Mesa("Mesa East", new Vector3(36f, 6f, 37f), new Vector3(16f, 12f, 7f), new Color(0.53f, 0.28f, 0.22f));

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
            sun.intensity = 2.2f;
            sun.shadows = LightShadows.Soft;

            var fillGo = new GameObject("Interior Fill");
            fillGo.transform.position = new Vector3(0f, 12f, 8f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.62f, 0.72f, 0.88f);
            fill.intensity = 6f;
            fill.range = 40f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.48f, 0.50f, 0.54f);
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
            fillSun.intensity = 1.35f;
            fillSun.shadows = LightShadows.None;

            AddPoint("High Bay A", new Vector3(-14f, 14f, 18f), new Color(1f, 0.86f, 0.72f), 18f, 36f);
            AddPoint("High Bay B", new Vector3(14f, 14f, 18f), new Color(1f, 0.86f, 0.72f), 18f, 36f);
            AddPoint("High Bay C", new Vector3(0f, 14f, 4f), new Color(0.62f, 0.75f, 1f), 14f, 34f);
            AddPoint("Jet Fill", new Vector3(4f, 7f, -5f), new Color(1f, 0.94f, 0.88f), 12f, 24f);
            AddPoint("Jet Key", new Vector3(1f, 4f, -4f), new Color(1f, 0.97f, 0.92f), 28f, 20f);
            AddPoint("Jet Rim", new Vector3(4f, 6f, 22f), new Color(0.72f, 0.82f, 1f), 34f, 30f);

            // Placeholder for the layered 2D character standee.
            var actor = new GameObject("Akari Placeholder");
            actor.transform.position = new Vector3(-1.5f, 0f, -3.5f);
            var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            torso.name = "Torso";
            torso.transform.SetParent(actor.transform, false);
            torso.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            torso.transform.localScale = new Vector3(0.38f, 0.85f, 0.32f);
            torso.GetComponent<MeshRenderer>().sharedMaterial = MakeMaterial("AkariSuit", new Color(0.78f, 0.38f, 0.44f), 0.05f, 0f);
            Object.DestroyImmediate(torso.GetComponent<Collider>());

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(actor.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            head.transform.localScale = new Vector3(0.3f, 0.32f, 0.3f);
            head.GetComponent<MeshRenderer>().sharedMaterial = MakeMaterial("AkariHelmet", new Color(0.78f, 0.72f, 0.72f), 0.15f, 0f);
            Object.DestroyImmediate(head.GetComponent<Collider>());

            var camGo = new GameObject("Canyon Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 250f;
            camGo.transform.position = new Vector3(0f, 5.0f, -24f);
            camGo.transform.LookAt(new Vector3(2f, 3.2f, 4f));
            camGo.AddComponent<AudioListener>();

            var cameraData = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = false;
            cameraData.volumeLayerMask = 0;

            Directory.CreateDirectory(Application.dataPath + "/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[CanyonHeat] Blockout built: " + ScenePath);
        }

        [MenuItem("Sora/UI/Capture Canyon Heat Blockout")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[CanyonHeat] No camera.");
                return;
            }

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.aspect = 16f / 9f;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes(CapturePath, tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log("[CanyonHeat] Wrote " + CapturePath);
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
