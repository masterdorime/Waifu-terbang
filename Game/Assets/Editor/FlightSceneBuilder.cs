using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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
    const string BrazilPath = "Assets/_Project/Scenes/Brazil.unity";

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
              halfWidth: 30f, wallHeight: 140f,
              circuit: Scaled(Waypoints, LayoutScale),
              heights: Scaled(Heights, LayoutScale),
              sections: Sections,
              // Tarnow is already flyable; keep its corners as they are.
              relaxWindow: 4, relaxRounds: 120, relaxMaxDrift: 120f, relaxTargetRadius: 80f);

    /// <summary>
    /// The Brazil corridor's numbers, in one place so the fitter, the builder and the probe
    /// cannot drift apart.
    /// </summary>
    public const float BrazilMinRadius = 45f;
    public const float BrazilMaxRadius = 150f;
    public const float BrazilSampleSpacing = 10f;
    public const float BrazilRoadWidth = 120f;
    public const float BrazilInnerClearance = 20f;
    public const float BrazilMinSide = 25f;
    public const float BrazilEdgeSmoothing = 80f;
    public const float BrazilClearanceMargin = 15f;

    /// <summary>Lap length the fitter scales the polygon to. Fillets shorten the lap, so the
    /// source trace is scaled up to land here instead of shrinking.</summary>
    public const float BrazilTargetLap = 28000f;
    public const float BrazilFlyFloor = 15f;
    public const float BrazilCeiling = 80f;
    public const float BrazilTargetAltitude = 40f;
    public const float BrazilFenceSpacing = 150f;

    /// <summary>The grid is where a multiplayer field is placed: five slots, two rows.</summary>
    public const int BrazilGridSlots = 5;
    public const float BrazilGridLaneSpacing = 24f;
    public const float BrazilGridRowSpacing = 35f;
    public const float BrazilGridFirstRowBack = 25f;

    /// <summary>Speed rings: a hoop every 700 m, 32 m across.</summary>
    public const float BrazilRingSpacing = 700f;
    public const float BrazilRingRadius = 32f;

    /// <summary>A real Su-57 is 20 m long; the canyon circuit's 34 m jet stays as it is.</summary>
    public const float BrazilJetLength = 20f;
    public const float BrazilCameraDistance = 20f;
    public const float BrazilCameraHeight = 7f;

    /// <summary>
    /// Second circuit: the Brazillian Grand Prix, as a sky archipelago — low banks, visible
    /// fences, floating islands and a cloud sea instead of rock walls and a plateau.
    /// <para>The corridor is a fixed 120 m of road split by the corner, so the map is roughly
    /// eight wingspans wide everywhere, hairpins included. The control polygon comes from
    /// BrazilLayoutFitted, which the authoring fitter generates from the source trace.</para>
    /// </summary>
    [MenuItem("Sora/Build/Brazil GP Scene")]
    public static void BuildBrazil() =>
        Build(BrazilPath, CourseShape.Circuit, radius: 600f, straight: 0f,
              halfWidth: 30f, wallHeight: 42f,
              circuit: BrazilLayoutFitted.Waypoints, heights: BrazilLayoutFitted.Heights,
              sections: null,
              theme: CourseTheme.Sky,
              // One lap of about four minutes; two or three would be an endurance race.
              laps: 1,
              fillet: true,
              jetLength: BrazilJetLength,
              cameraDistance: BrazilCameraDistance,
              cameraHeight: BrazilCameraHeight);

    /// <summary>
    /// Uniform scale on the authored layout. Scaling the circuit up is the cheapest way to buy
    /// corner radius: every bend grows by the same factor as the lap, so the tightest corners
    /// stop fighting the corridor width.
    /// </summary>
    const float LayoutScale = 1.5f;

    static Vector2[] Scaled(Vector2[] pts, float s)
    {
        var scaled = new Vector2[pts.Length];
        for (int i = 0; i < pts.Length; i++) scaled[i] = pts[i] * s;
        return scaled;
    }

    static float[] Scaled(float[] values, float s)
    {
        var scaled = new float[values.Length];
        for (int i = 0; i < values.Length; i++) scaled[i] = values[i] * s;
        return scaled;
    }

    /// <summary>
    /// The lap's rhythm, as fractions of the perimeter. Wide, shallow valleys let the horizon
    /// and the mesas in; narrow, tall slots take them away again. Blended over ~450 m.
    /// </summary>
    static readonly CourseSection[] Sections =
    {
        // 0–10%: the start ridge. Wide and shallow, so the first thing you see is the world.
        new CourseSection { start = 0.00f, end = 0.10f, halfWidth = 120f, wallHeight = 60f },
        // 19–31%: the low basin — a wide bowl for holding a long drift.
        new CourseSection { start = 0.19f, end = 0.31f, halfWidth = 130f, wallHeight = 58f },
        // 45–58%: the long run, open enough to spend nitro with a view.
        new CourseSection { start = 0.45f, end = 0.58f, halfWidth = 110f, wallHeight = 72f },
        // 58–68%: the chicane, closed down to a slot.
        new CourseSection { start = 0.58f, end = 0.68f, halfWidth = 32f, wallHeight = 200f },
        // 68–76%: a tunnel. Low walls plus a roof, so the canyon closes over the aircraft.
        new CourseSection { start = 0.68f, end = 0.76f, halfWidth = 55f, wallHeight = 62f, roof = true },
        // 80–90%: the western return, a second slot at speed.
        new CourseSection { start = 0.80f, end = 0.90f, halfWidth = 36f, wallHeight = 180f }
    };

    /// <summary>
    /// Autodromo di Tarnow layout, taken from a Lapwerks track definition (42 nodes),
    /// scaled x1.152 to land at ~7000 m (63 s a lap at 400 km/h) and rotated so the loop
    /// begins on the original start node. Heights are the same nodes' elevations at the
    /// same scale, so the circuit climbs and falls ~91 m instead of running dead flat.
    /// </summary>
    static readonly Vector2[] Waypoints =
    {
        new Vector2(657.4f, 1202.8f),   // elev 22.5
        new Vector2(480.6f, 1206.7f),   // elev 45.9
        new Vector2(306.2f, 1207.1f),   // elev 68.7
        new Vector2(198.0f, 1159.5f),   // elev 63.8
        new Vector2(325.8f, 947.6f),    // elev 61.9
        new Vector2(425.1f, 814.1f),    // elev 40.3
        new Vector2(617.8f, 761.4f),    // elev 14.1
        new Vector2(548.9f, 486.5f),    // elev -10.5
        new Vector2(573.5f, 292.4f),    // elev 14.7
        new Vector2(745.1f, 160.1f),    // elev 61.9
        new Vector2(892.3f, 222.1f),    // elev 51.0
        new Vector2(1039.4f, 284.0f),   // elev 44.7
        new Vector2(1037.8f, 420.4f),   // elev 26.7
        new Vector2(1036.2f, 556.8f),   // elev 14.1
        new Vector2(1155.7f, 626.8f),   // elev 26.3
        new Vector2(1317.3f, 538.1f),   // elev 48.8
        new Vector2(1478.9f, 449.5f),   // elev 42.6
        new Vector2(1522.9f, 437.6f),   // elev 42.4
        new Vector2(1577.7f, 397.9f),   // elev 36.0
        new Vector2(1602.8f, 381.5f),   // elev 32.9
        new Vector2(1824.9f, 340.0f),   // elev 38.0
        new Vector2(1883.8f, 575.9f),   // elev 55.2
        new Vector2(1977.8f, 616.7f),   // elev 41.4
        new Vector2(1919.8f, 761.4f),   // elev 20.4
        new Vector2(1861.9f, 906.0f),   // elev 0.0
        new Vector2(1728.7f, 920.8f),   // elev -4.9
        new Vector2(1595.5f, 935.5f),   // elev 13.1
        new Vector2(1462.5f, 950.3f),   // elev 30.4
        new Vector2(1461.7f, 1116.4f),  // elev 13.6
        new Vector2(1411.0f, 1183.2f),  // elev 18.1
        new Vector2(1187.8f, 1190.9f),  // elev 41.3
        new Vector2(882.4f, 1179.8f)    // elev 27.1
    };

    /// <summary>
    /// Source elevations x1.152, parallel to <see cref="Waypoints"/>. Range -12 m to +79 m.
    /// This is the single place to exaggerate if the circuit needs more drama: multiply the
    /// whole array by a constant and the lap gains or loses verticality without changing shape.
    /// </summary>
    static readonly float[] Heights =
    {
         25.9f,  52.9f,  79.1f,  73.5f,  71.3f,  46.4f,  16.2f,
        -12.1f,  16.9f,  71.3f,  58.8f,  51.5f,  30.8f,  16.2f,
         30.3f,  56.2f,  49.1f,  48.8f,  41.5f,  37.9f,  43.8f,
         63.6f,  47.7f,  23.5f,   0.0f,  -5.6f,  15.1f,  35.0f,
         15.7f,  20.9f,  47.6f,  31.2f
    };

    [MenuItem("Sora/Build/Flight Test Scene (ring)")]
    public static void BuildRing() =>
        Build(RingPath, CourseShape.Circle, radius: 600f, straight: 0f,
              halfWidth: 55f, wallHeight: 140f);

    [MenuItem("Sora/Build/Hairpin Test Scene (stadium)")]
    public static void BuildHairpin() =>
        Build(HairpinPath, CourseShape.Stadium, radius: 80f, straight: 900f,
              halfWidth: 30f, wallHeight: 140f);

    static void EnsureNormalMap(string assetPath)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null || importer.textureType == TextureImporterType.NormalMap) return;

        importer.textureType = TextureImporterType.NormalMap;
        importer.SaveAndReimport();
    }

    const string JetPath = "Assets/_Project/Art/Models/SukhoiSu57.fbx";

    /// <summary>
    /// Places the Su-57 under the player root as a BAKED static mesh.
    /// <para>The source is a skinned rig whose root bone carries a 140x lossy scale while the
    /// renderer carries 1.4x, and its mesh bounds include an invisible "Void" material group —
    /// so the reported size and the drawn size disagree by about 2.6x. Baking removes the rig,
    /// and the scale below is calibrated against the drawn size, not the bounds.</para>
    /// </summary>
    static bool TryAddJetModel(Transform parent, float targetLength)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(JetPath);
        if (prefab == null)
        {
            Debug.LogWarning($"[Sora] no jet model at {JetPath}; using placeholder boxes");
            return false;
        }

        var source = Object.Instantiate(prefab);
        var skinned = source.GetComponentInChildren<SkinnedMeshRenderer>();

        if (skinned == null || skinned.sharedMesh == null)
        {
            Debug.LogWarning("[Sora] jet model has no skinned mesh; using placeholder boxes");
            Object.DestroyImmediate(source);
            return false;
        }

        var baked = new Mesh { name = "Su57Baked" };
        skinned.BakeMesh(baked);

        // BakeMesh does not refresh Mesh.bounds — reading it before this returns the SOURCE
        // mesh's extents, which is why the aircraft came out a third of its intended size.
        baked.RecalculateBounds();

        float length = Mathf.Max(baked.bounds.size.z, 0.01f);
        float scale = targetLength / length;

        var holder = new GameObject("Su57");
        holder.transform.SetParent(parent, false);
        holder.transform.localScale = Vector3.one * scale;
        holder.transform.localPosition = Vector3.zero;
        // The model's nose is along its local +Z, which already matches the simulation's forward.
        holder.transform.localRotation = Quaternion.identity;

        var body = new GameObject("Body");
        body.transform.SetParent(holder.transform, false);
        body.transform.localPosition = -baked.bounds.center;
        body.AddComponent<MeshFilter>().sharedMesh = baked;

        var renderer = body.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = skinned.sharedMaterials;

        Debug.Log($"[Sora] jet baked: length {length:0.00} m -> scale x{scale:0.00} " +
                  $"(visible length {targetLength:0} m); body lossy scale " +
                  $"{body.transform.lossyScale.ToString("0.000")}; " +
                  $"world bounds {renderer.bounds.size.ToString("0.00")}; " +
                  $"centre offset {(renderer.bounds.center - parent.position).magnitude:0.00} m");

        Object.DestroyImmediate(source);

        foreach (var r in holder.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;

            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;

                var m = new Material(mats[i]);
                string n = m.name.ToLowerInvariant();

                if (n.Contains("glass"))
                {
                    m.SetColor("_BaseColor", new Color(0.05f, 0.09f, 0.12f));
                    m.SetFloat("_Smoothness", 0.85f);
                }
                else if (n.Contains("void") || n.Contains("outline"))
                {
                    m.SetColor("_BaseColor", new Color(0.07f, 0.06f, 0.07f));
                    m.SetFloat("_Smoothness", 0.2f);
                }
                else
                {
                    m.SetColor("_BaseColor", new Color(0.78f, 0.30f, 0.37f));
                    m.SetFloat("_Smoothness", 0.35f);
                }

                mats[i] = m;
            }

            r.sharedMaterials = mats;
        }

        return true;
    }

    /// <summary>
    /// Shadow range and HDR live on the URP asset, not the light. The default 50 m shadow
    /// distance is invisible at 400 km/h, which is why shadows looked broken before.
    /// </summary>
    static void ConfigurePipeline()
    {
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null)
        {
            Debug.LogWarning("[Sora] no URP asset; shadows and HDR left at defaults");
            return;
        }

        urp.shadowDistance = 340f;
        urp.shadowCascadeCount = 4;
        urp.supportsHDR = true;

        EditorUtility.SetDirty(urp);
        AssetDatabase.SaveAssets();
    }

    /// <summary>
    /// One global volume: ACES tone mapping, bloom, colour grading and a vignette. Saved as an
    /// asset so it survives scene rebuilds and can be tuned by hand afterwards.
    /// </summary>
    static void AddPostProcessing()
    {
        const string dir = "Assets/_Project/Settings";
        const string path = dir + "/SoraPost.asset";

        Directory.CreateDirectory(dir);
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null)
            AssetDatabase.DeleteAsset(path);

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        var tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);

        var grade = profile.Add<ColorAdjustments>(true);
        grade.postExposure.Override(0.15f);
        grade.contrast.Override(14f);
        grade.saturation.Override(10f);
        grade.colorFilter.Override(new Color(1f, 0.97f, 0.93f));

        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.55f);
        bloom.threshold.Override(1.05f);
        bloom.scatter.Override(0.65f);

        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.28f);
        vignette.smoothness.Override(0.45f);

        var go = new GameObject("Post");
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        volume.profile = profile;
    }

    static void Build(string scenePath, CourseShape shape, float radius, float straight,
                      float halfWidth, float wallHeight, Vector2[] circuit = null,
                      float[] heights = null, CourseSection[] sections = null,
                      int relaxWindow = 4, int relaxRounds = 80,
                      float relaxMaxDrift = 120f, float relaxTargetRadius = 150f,
                      CourseTheme theme = CourseTheme.Canyon, int laps = 3,
                      bool fillet = false, float jetLength = 34f,
                      float cameraDistance = 30f, float cameraHeight = 10f)
    {
        // Normal maps must be imported as normal maps, not as colour. Resource textures are
        // plain JPGs, so this is the one import setting the generated scene depends on.
        EnsureNormalMap("Assets/_Project/Resources/Textures/rock_normal.jpg");
        EnsureNormalMap("Assets/_Project/Resources/Textures/asphalt_normal.jpg");
        EnsureNormalMap("Assets/_Project/Resources/Textures/sand_normal.jpg");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---- Lighting -------------------------------------------------------
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.65f;
        sun.color = new Color(1f, 0.92f, 0.80f);
        sunGo.transform.rotation = Quaternion.Euler(42f, 28f, 0f);

        // Real shadows are the difference between "coloured box" and "place": the sheltered
        // wall falls away and the floor picks up the wall line.
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sun.shadowBias = 0.05f;
        sun.shadowNormalBias = 0.4f;

        ConfigurePipeline();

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
        // Ambient is the light that removes all the shadow. Half of it, so the sun can read.
        RenderSettings.ambientLight = new Color(0.30f, 0.31f, 0.34f);

        // Gradient sky instead of one flat clear colour: mint overhead, pale haze at the
        // horizon, warm dust below it. A skybox is drawn without fog, so the bands survive
        // while distant rock still fades into the horizon colour.
        Shader gradient = Shader.Find("Skybox/Gradient");
        bool hasSky = gradient != null;

        if (hasSky)
        {
            var sky = new Material(gradient) { name = "SoraSky" };

            if (theme == CourseTheme.Sky)
            {
                // Open sky: deep blue overhead, pale blue at the horizon, cloud white below.
                sky.SetColor("_Color1", new Color(0.22f, 0.48f, 0.80f));
                sky.SetColor("_Color2", new Color(0.72f, 0.86f, 0.96f));
                sky.SetColor("_Color3", new Color(0.88f, 0.92f, 0.97f));
            }
            else
            {
                sky.SetColor("_Color1", new Color(0.32f, 0.64f, 0.72f));
                sky.SetColor("_Color2", new Color(0.70f, 0.86f, 0.84f));
                sky.SetColor("_Color3", new Color(0.80f, 0.72f, 0.62f));
            }

            sky.SetFloat("_Exponent", 1.2f);
            RenderSettings.skybox = sky;
        }

        // Fog matches the horizon band, so far rock dissolves into the sky rather than into a
        // colour the sky no longer has. The archipelago is far more open, so its fog reaches.
        RenderSettings.fog = true;
        RenderSettings.fogColor = theme == CourseTheme.Sky
            ? new Color(0.78f, 0.88f, 0.96f)
            : new Color(0.70f, 0.86f, 0.84f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = theme == CourseTheme.Sky ? 1500f : 900f;
        RenderSettings.fogEndDistance = theme == CourseTheme.Sky ? 6500f : 3400f;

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
        if (heights != null) course.waypointHeights = heights;
        if (sections != null) course.sections = sections;

        course.relaxWindow = relaxWindow;
        course.relaxRounds = relaxRounds;
        course.relaxMaxDrift = relaxMaxDrift;
        course.relaxTargetRadius = relaxTargetRadius;
        course.theme = theme;

        if (fillet)
        {
            course.filletPath = true;
            course.filletMinRadius = BrazilMinRadius;
            course.filletMaxRadius = BrazilMaxRadius;
            course.sampleSpacing = BrazilSampleSpacing;
            course.roadWidth = BrazilRoadWidth;
            course.innerClearance = BrazilInnerClearance;
            course.minSide = BrazilMinSide;
            course.edgeSmoothing = BrazilEdgeSmoothing;
            course.flyFloor = BrazilFlyFloor;
            course.ceilingHeight = BrazilCeiling;
            course.targetAltitude = BrazilTargetAltitude;
            course.fenceSpacing = BrazilFenceSpacing;
            course.gridSlots = BrazilGridSlots;
            course.gridLaneSpacing = BrazilGridLaneSpacing;
            course.gridRowSpacing = BrazilGridRowSpacing;
            course.gridFirstRowBack = BrazilGridFirstRowBack;
            course.ringSpacing = BrazilRingSpacing;
            course.ringRadius = BrazilRingRadius;
        }

        // Build at author time so the canyon is visible in edit mode. Otherwise the scene
        // shows nothing but sky until Play, which reads as "the game is broken".
        course.Build();

        // ---- Player plane ---------------------------------------------------
        var planeRoot = new GameObject("PlayerPlane");
        planeRoot.transform.position = course.SpawnPoint;
        planeRoot.transform.rotation = course.RotationAt(0f);

        if (TryAddJetModel(planeRoot.transform, jetLength))
        {
            // The Su-57 is a 17 m aircraft, so the chase camera has to sit further back than
            // the 9 m box placeholder needed.
        }
        else
        {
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
        }

        var runner = planeRoot.AddComponent<SimRunner>();
        runner.course = course;
        runner.profile = PlaneProfile.CreateDefault();

        // ---- Camera ---------------------------------------------------------
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 8000f;
        cam.clearFlags = hasSky ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.66f, 0.82f, 0.82f);   // fallback if the sky shader is missing
        cam.fieldOfView = 70f;

        // URP cameras ignore volumes unless post-processing is switched on per camera, and the
        // URP default is off.
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        camGo.transform.position = course.SpawnPoint + Vector3.up * 5f - Vector3.forward * 17f;

        var chase = camGo.AddComponent<ChaseCamera>();
        chase.target = runner;
        chase.course = course;
        // Framing for the 48 m mesh (roughly a 14 m aircraft once the invisible groups are
        // discounted): far enough back to see the road, high enough to look over the tail.
        chase.distance = cameraDistance;
        chase.height = cameraHeight;

        var race = camGo.AddComponent<RaceProgress>();
        race.runner = runner;
        race.course = course;
        race.totalLaps = laps;

        var hud = camGo.AddComponent<DebugHud>();
        hud.runner = runner;
        hud.race = race;

        AddPostProcessing();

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
    /// Rebuilds Circuit.unity from code, then builds the Windows player. BuildPlayer alone
    /// reuses whatever the scene already has serialized, so layout changes (new waypoints,
    /// heights) need this entry point or they never reach the executable.
    /// </summary>
    public static void RebuildCircuitAndPlayer()
    {
        BuildCircuit();
        BuildPlayer();
    }

    /// <summary>
    /// Builds a Windows player of the circuit. Useful for verification without opening the
    /// editor, for sharing a playable build, and required at ship time anyway.
    ///   Unity.exe -batchmode -quit -projectPath Game -executeMethod FlightSceneBuilder.BuildPlayer
    /// </summary>
    /// <summary>Rebuilds the Brazil scene from code, then builds its player.</summary>
    public static void RebuildBrazilAndPlayer()
    {
        BuildBrazil();

        // Never ship a corridor that fails its own acceptance checks: the road width, the
        // radius floor, nothing solid inside the flyable corridor, and the gap between
        // separate stretches all have to hold before a player is worth building.
        if (!CourseProbe.Probe(BrazilPath))
        {
            Debug.LogError("[Sora] Brazil failed its acceptance checks — player not built");
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        BuildPlayerFor(BrazilPath, "Builds/BrazilGP.exe");
    }

    [MenuItem("Sora/Build/Windows Player")]
    public static void BuildPlayer() => BuildPlayerFor(CircuitPath, "Builds/SoraCircuitGP.exe");

    static void BuildPlayerFor(string scenePath, string outPath)
    {
        var options = new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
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
