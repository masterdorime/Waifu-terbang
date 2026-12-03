using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Sora.Gameplay;
using Sora.Sim;

/// <summary>
/// Builds the M1 playable test scenes headlessly:
///   Unity.exe -batchmode -nographics -projectPath Game -executeMethod FlightSceneBuilder.BuildAll
/// </summary>
public static class FlightSceneBuilder
{
    const string RingPath = "Assets/_Project/Scenes/FlightTest.unity";
    const string HairpinPath = "Assets/_Project/Scenes/HairpinTest.unity";

    const string CircuitPath = "Assets/_Project/Scenes/Circuit.unity";

    [MenuItem("Sora/Build/All Test Scenes")]
    public static void BuildAll()
    {
        BuildRing();
        BuildHairpin();
        BuildCircuit();
    }

    /// <summary>
    /// The real course: a closed waypoint loop long enough to lap in about 75 seconds at
    /// racing speed. Roughly 8.5 km.
    /// </summary>
    [MenuItem("Sora/Build/Circuit (long track)")]
    public static void BuildCircuit() =>
        Build(CircuitPath, CourseShape.Circuit, radius: 600f, straight: 0f,
              halfWidth: 55f, wallHeight: 140f, circuit: Waypoints);

    static readonly Vector2[] Waypoints =
    {
        new Vector2(0f, 0f),
        new Vector2(1200f, 0f),
        new Vector2(1800f, 400f),
        new Vector2(2000f, 1100f),
        new Vector2(1600f, 1600f),
        new Vector2(1900f, 2200f),
        new Vector2(1400f, 2600f),
        new Vector2(700f, 2550f),
        new Vector2(250f, 2100f),
        new Vector2(450f, 1600f),
        new Vector2(-100f, 1250f),
        new Vector2(-350f, 600f),
        new Vector2(-250f, 200f)
    };

    [MenuItem("Sora/Build/Flight Test Scene (ring)")]
    public static void BuildRing() =>
        Build(RingPath, CourseShape.Circle, radius: 600f, straight: 0f,
              halfWidth: 55f, wallHeight: 140f);

    [MenuItem("Sora/Build/Hairpin Test Scene (stadium)")]
    public static void BuildHairpin() =>
        Build(HairpinPath, CourseShape.Stadium, radius: 80f, straight: 900f,
              halfWidth: 30f, wallHeight: 140f);

    static void Build(string scenePath, CourseShape shape, float radius, float straight,
                      float halfWidth, float wallHeight, Vector2[] circuit = null)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---- Lighting -------------------------------------------------------
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.15f;
        sun.color = new Color(1f, 0.93f, 0.82f);
        sunGo.transform.rotation = Quaternion.Euler(42f, 28f, 0f);

        // Fill light from the opposite quarter. A single sun leaves the whole near wall in
        // shade, which reads as a flat brown slab no matter how good the geometry is.
        var fillGo = new GameObject("Fill");
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.45f;
        fill.color = new Color(0.58f, 0.66f, 0.82f);
        fill.shadows = LightShadows.None;
        fillGo.transform.rotation = Quaternion.Euler(28f, 205f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.55f);
        // Cool mint haze against warm rock: the complementary split from the reference art.
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.60f, 0.75f, 0.75f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 700f;
        RenderSettings.fogEndDistance = 2600f;

        // ---- Course ---------------------------------------------------------
        var courseGo = new GameObject("Course");
        courseGo.AddComponent<MeshFilter>();
        var courseRenderer = courseGo.AddComponent<MeshRenderer>();
        courseRenderer.sharedMaterial = MakeMaterial(new Color(0.55f, 0.40f, 0.33f), "GrayboxCourse");

        var course = courseGo.AddComponent<CorridorCourse>();
        course.shape = shape;
        course.radius = radius;
        course.straightLength = straight;
        course.halfWidth = halfWidth;
        course.wallHeight = wallHeight;
        course.segments = shape switch
        {
            CourseShape.Circuit => 960,
            CourseShape.Stadium => 480,
            _ => 320
        };
        if (circuit != null) course.waypoints = circuit;

        // Build at author time so the canyon is visible in edit mode. Otherwise the scene
        // shows nothing but sky until Play, which reads as "the game is broken".
        course.Build();

        // ---- Player plane ---------------------------------------------------
        var planeRoot = new GameObject("PlayerPlane");
        planeRoot.transform.position = course.SpawnPoint;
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
        MakeBox(planeRoot.transform, "Exhaust", new Vector3(0f, 0f, -4.9f),
                new Vector3(1.1f, 1.1f, 1.2f), new Color(0.45f, 0.16f, 0.19f));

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
        cam.backgroundColor = new Color(0.66f, 0.82f, 0.82f);   // pale mint sky, per reference
        cam.fieldOfView = 70f;
        camGo.transform.position = course.SpawnPoint + Vector3.up * 5f - Vector3.forward * 17f;

        var chase = camGo.AddComponent<ChaseCamera>();
        chase.target = runner;
        chase.course = course;

        var race = camGo.AddComponent<RaceProgress>();
        race.runner = runner;
        race.course = course;
        race.totalLaps = 3;

        var hud = camGo.AddComponent<DebugHud>();
        hud.runner = runner;
        hud.race = race;

        // ---- Save -----------------------------------------------------------
        System.IO.Directory.CreateDirectory(Application.dataPath + "/_Project/Scenes");
        EditorSceneManager.SaveScene(scene, scenePath);

        // NOTE: deliberately does NOT touch EditorBuildSettings.scenes.
        // That is a single tracked YAML file; two agents adding scenes to it produces an
        // unavoidable merge conflict. Build-settings ownership belongs to the UI owner, whose
        // scenes are the entry point. Add test scenes there by hand when needed.

        AssetDatabase.SaveAssets();
        Debug.Log($"[Sora] Scene built: {scenePath}  ({course.Perimeter:0} m loop, " +
                  $"{course.Perimeter / 111f:0} s per lap at 400 km/h)");
    }

    /// <summary>
    /// Builds a Windows player of the circuit. Useful for verification without opening the
    /// editor, for sharing a playable build, and required at ship time anyway.
    ///   Unity.exe -batchmode -quit -projectPath Game -executeMethod FlightSceneBuilder.BuildPlayer
    /// </summary>
    [MenuItem("Sora/Build/Windows Player")]
    public static void BuildPlayer()
    {
        const string outPath = "Builds/SoraCircuitGP.exe";

        var options = new BuildPlayerOptions
        {
            scenes = new[] { CircuitPath },
            locationPathName = outPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        var report = UnityEditor.BuildPipeline.BuildPlayer(options);
        var summary = report.summary;

        Debug.Log($"[Sora] Player build: {summary.result}, " +
                  $"{summary.totalSize / (1024f * 1024f):0.0} MB -> {outPath}");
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

        go.GetComponent<MeshRenderer>().sharedMaterial = MakeMaterial(color, name + "_Mat");
        return go;
    }

    static Material MakeMaterial(Color color, string name)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                        ?? Shader.Find("Universal Render Pipeline/Unlit")
                        ?? Shader.Find("Standard");

        if (shader == null)
        {
            Debug.LogError("[Sora] No usable shader found.");
            return null;
        }

        var mat = new Material(shader) { name = name };

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);

        return mat;
    }
}
