using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Sora.Gameplay;
using Sora.Sim;

/// <summary>
/// Builds the M1 playable test scene headlessly:
///   Unity.exe -batchmode -nographics -projectPath Game -executeMethod FlightSceneBuilder.BuildFlightTest
/// </summary>
public static class FlightSceneBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/FlightTest.unity";

    [MenuItem("Sora/Build/Flight Test Scene")]
    public static void BuildFlightTest()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---- Lighting -------------------------------------------------------
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.15f;
        sun.color = new Color(1f, 0.93f, 0.82f);
        sunGo.transform.rotation = Quaternion.Euler(42f, 28f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.42f, 0.40f, 0.38f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.91f, 0.85f, 0.75f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 900f;
        RenderSettings.fogEndDistance = 3200f;

        // ---- Course ---------------------------------------------------------
        var courseGo = new GameObject("Course");
        courseGo.AddComponent<MeshFilter>();
        var courseRenderer = courseGo.AddComponent<MeshRenderer>();
        courseRenderer.sharedMaterial = MakeMaterial(
            new Color(0.55f, 0.40f, 0.33f), "GrayboxCourse");
        var course = courseGo.AddComponent<CorridorCourse>();

        // ---- Player plane ---------------------------------------------------
        var planeRoot = new GameObject("PlayerPlane");
        planeRoot.transform.position = course.PointAt(0f);
        planeRoot.transform.rotation = course.RotationAt(0f);

        MakeBox(planeRoot.transform, "Fuselage", new Vector3(0f, 0f, 0f),
                new Vector3(1.6f, 1.2f, 9f), new Color(0.79f, 0.31f, 0.38f));
        MakeBox(planeRoot.transform, "WingL", new Vector3(-3.4f, 0f, 0.6f),
                new Vector3(5.2f, 0.22f, 2.4f), new Color(0.66f, 0.24f, 0.30f));
        MakeBox(planeRoot.transform, "WingR", new Vector3(3.4f, 0f, 0.6f),
                new Vector3(5.2f, 0.22f, 2.4f), new Color(0.66f, 0.24f, 0.30f));
        MakeBox(planeRoot.transform, "TailFin", new Vector3(0f, 1.6f, -3.9f),
                new Vector3(0.22f, 2.2f, 1.8f), new Color(0.80f, 0.78f, 0.75f));
        MakeBox(planeRoot.transform, "TailPlane", new Vector3(0f, 0.2f, -4f),
                new Vector3(3.4f, 0.18f, 1.2f), new Color(0.80f, 0.78f, 0.75f));

        var exhaust = MakeBox(planeRoot.transform, "Exhaust", new Vector3(0f, 0f, -4.9f),
                new Vector3(1.1f, 1.1f, 1.2f), new Color(0.45f, 0.16f, 0.19f));
        exhaust.name = "Exhaust";

        var runner = planeRoot.AddComponent<SimRunner>();
        runner.course = course;
        runner.profile = PlaneProfile.CreateDefault();

        // ---- Camera ---------------------------------------------------------
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 8000f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.53f, 0.61f, 0.72f);
        cam.fieldOfView = 70f;
        camGo.transform.position = course.PointAt(0f) + Vector3.up * 5f - Vector3.forward * 17f;

        var chase = camGo.AddComponent<ChaseCamera>();
        chase.target = runner;

        var hud = camGo.AddComponent<DebugHud>();
        hud.runner = runner;

        AddLightRigHelper(camGo);

        // ---- Save -----------------------------------------------------------
        System.IO.Directory.CreateDirectory(Application.dataPath + "/_Project/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };

        AssetDatabase.SaveAssets();
        Debug.Log("[Sora] Flight test scene built: " + ScenePath);
    }

    static void AddLightRigHelper(GameObject camGo)
    {
        // Camera follows the runner; nothing else needed yet.
        camGo.isStatic = false;
    }

    static GameObject MakeBox(Transform parent, string name, Vector3 localPos,
                              Vector3 size, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;

        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = MakeMaterial(color, name + "_Mat");
        return go;
    }

    static Material MakeMaterial(Color color, string name)
    {
        Shader shader = FindFirstShader(
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Unlit",
            "Standard");

        var mat = new Material(shader) { name = name };

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);

        return mat;
    }

    static Shader FindFirstShader(params string[] candidates)
    {
        var found = new List<string>();
        foreach (string name in candidates)
        {
            Shader s = Shader.Find(name);
            if (s != null)
            {
                found.Add(name);
                return s;
            }
        }

        Debug.LogError("[Sora] No shader found among: " + string.Join(", ", candidates));
        return null;
    }
}
