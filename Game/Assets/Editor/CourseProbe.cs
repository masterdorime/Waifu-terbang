using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Sora.Gameplay;
using Sora.Sim;

/// <summary>
/// Compiles the circuit and reports whether the corridor can ever overlap itself, then dumps
/// the footprint so it can be plotted from above.
/// <para>   Unity.exe -batchmode -quit -projectPath Game -executeMethod CourseProbe.RunBrazil</para>
/// <para>Two failures are checked: a sweep wider than its corner radius (the mesh folds), and
/// two separate stretches of lap whose corridors intersect (the road is buried in walls).</para>
/// <para>The fillet corridor adds the acceptance checks that make the map raceable: the road
/// width, the narrowest side, the corner radius floor, that nothing solid stands inside the
/// flyable corridor, and the gap between separate stretches.</para>
/// </summary>
public static class CourseProbe
{
    const string ScenePath = "Assets/_Project/Scenes/Circuit.unity";
    const string BrazilScenePath = "Assets/_Project/Scenes/Brazil.unity";

    [MenuItem("Sora/Debug/Probe Circuit")]
    public static void Run() => Probe(ScenePath);

    [MenuItem("Sora/Debug/Probe Brazil")]
    public static void RunBrazil() => Probe(BrazilScenePath);

    /// <summary>
    /// Probes Brazil and fails the run if the corridor misses an acceptance check. In batch
    /// mode this exits non-zero, so a build pipeline stops before it ships a broken map.
    /// </summary>
    [MenuItem("Sora/Debug/Assert Brazil")]
    public static void AssertBrazil()
    {
        if (Probe(BrazilScenePath)) return;

        Debug.LogError("[Sora] probe: Brazil failed its acceptance checks");
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }

    /// <summary>True when every check passed.</summary>
    public static bool Probe(string scenePath)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        var course = UnityEngine.Object.FindFirstObjectByType<CorridorCourse>();
        if (course == null)
        {
            Debug.LogError("[Sora] probe: no CorridorCourse in the scene");
            return false;
        }

        course.Build();

        int n = course.SegmentCount;
        if (n == 0)
        {
            Debug.LogError("[Sora] probe: course did not compile");
            return false;
        }

        bool ok = true;

        // ---- Footprint dump ---------------------------------------------------
        var sb = new StringBuilder();
        sb.AppendLine("index,latX,latZ,px,pz,left,right,halfWidth,wallHeight");

        var positions = new Vector3[n];
        var tangents = new Vector3[n];

        for (int i = 0; i < n; i++)
        {
            Vector3 p = course.SamplePosition(i);
            Vector3 q = course.SamplePosition((i + 1) % n);
            Vector3 tangent = (q - p).normalized;
            Vector3 lateral = Vector3.Cross(Vector3.up, tangent).normalized;

            positions[i] = p;
            tangents[i] = tangent;

            sb.Append(i.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(lateral.x.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',')
              .Append(lateral.z.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',')
              .Append(p.x.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
              .Append(p.z.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
              .Append(course.SampleLeftEdge(i).ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
              .Append(course.SampleRightEdge(i).ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
              .Append(course.SampleHalfWidth(i).ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
              .Append(course.SampleWallHeight(i).ToString("0.00", CultureInfo.InvariantCulture))
              .AppendLine();
        }

        string outPath = Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
            "AppData", "Local", "Temp", "opencode", "footprint.csv");

        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        File.WriteAllText(outPath, sb.ToString());

        Debug.Log($"[Sora] probe: {n} samples, perimeter {course.Perimeter:0} m");

        // ---- Overlap check ----------------------------------------------------
        var left = new float[n];
        var right = new float[n];
        for (int i = 0; i < n; i++)
        {
            left[i] = course.SampleLeftEdge(i);
            right[i] = course.SampleRightEdge(i);
        }

        // Separate stretches of lap: at least 400 m apart along the track. Pairs closer than
        // that are the two sides of one corner, which the inside-edge cap already handles.
        float clearance = CourseClearance.Worst(positions, tangents, left, right,
                                                course.Perimeter, 400f, out int worstI, out int worstJ);

        Debug.Log($"[Sora] probe: tightest clearance {clearance:0} m " +
                  $"(samples {worstI} / {worstJ})");

        if (clearance < 0f)
        {
            Debug.LogError($"[Sora] probe: two stretches of lap overlap by {-clearance:0} m");
            ok = false;
        }

        // A wide corridor needs a stricter test: two stretches 250 m apart along the lap can
        // still be side by side, and with 120 m of road between them that is a collision.
        float nearClearance = CourseClearance.Worst(positions, tangents, left, right,
                                                    course.Perimeter, 250f,
                                                    out int nearI, out int nearJ);
        Debug.Log($"[Sora] probe: tightest clearance at 250 m of lap " +
                  $"{nearClearance:0} m (samples {nearI} / {nearJ})");

        // Tightest corner, so a section can be launched there with -start <fraction>.
        float minRadius = float.MaxValue;
        int minIndex = 0;
        for (int i = 0; i < n; i++)
        {
            Vector3 a = course.SamplePosition((i - 6 + n) % n);
            Vector3 b = course.SamplePosition(i);
            Vector3 c = course.SamplePosition((i + 6) % n);

            float la = Vector3.Distance(a, b);
            float lb = Vector3.Distance(b, c);
            float lc = Vector3.Distance(a, c);
            float area2 = Mathf.Abs((b.x - a.x) * (c.z - a.z) - (b.z - a.z) * (c.x - a.x));

            if (area2 < 1e-3f) continue;

            float radius = (la * lb * lc) / (2f * area2);
            if (radius < minRadius) { minRadius = radius; minIndex = i; }
        }

        Debug.Log($"[Sora] probe: tightest corner {minRadius:0} m at lap " +
                  $"{(float)minIndex / n:0.000} (-start {(float)minIndex / n:0.00})");
        Debug.Log($"[Sora] probe: footprint -> {outPath}");

        if (!course.UsesFilletPath) return ok;

        // ---- Fillet corridor acceptance ---------------------------------------
        float minWidth = float.MaxValue;
        float minSide = float.MaxValue;

        for (int i = 0; i < n; i++)
        {
            minWidth = Mathf.Min(minWidth, left[i] + right[i]);
            minSide = Mathf.Min(minSide, Mathf.Min(left[i], right[i]));
        }

        Debug.Log($"[Sora] probe: road width min {minWidth:0.0} m, " +
                  $"narrowest side {minSide:0.0} m, " +
                  $"min corner radius {course.MinFilletRadius:0.0} m, " +
                  $"{course.TooTightCorners.Length} corners under the floor, " +
                  $"{course.GeometryViolations} geometry violations");

        if (minWidth < course.roadWidth - 0.5f)
        {
            Debug.LogError($"[Sora] probe: the road narrows to {minWidth:0.0} m, " +
                           $"under its {course.roadWidth:0} m width");
            ok = false;
        }

        if (minSide < course.minSide - 0.5f)
        {
            Debug.LogError($"[Sora] probe: one side drops to {minSide:0.0} m, " +
                           $"under the {course.minSide:0} m floor");
            ok = false;
        }

        if (course.TooTightCorners.Length > 0)
        {
            Debug.LogError($"[Sora] probe: {course.TooTightCorners.Length} corners cannot " +
                           $"reach the {course.filletMinRadius:0} m radius floor — re-author " +
                           "the layout");
            ok = false;
        }

        if (course.MinFilletRadius < course.filletMinRadius - 0.5f)
        {
            Debug.LogError($"[Sora] probe: the tightest corner is {course.MinFilletRadius:0.0} m, " +
                           $"under the {course.filletMinRadius:0} m floor");
            ok = false;
        }

        if (course.GeometryViolations > 0)
        {
            Debug.LogError($"[Sora] probe: {course.GeometryViolations} posts or rails stand " +
                           "inside the flyable corridor");
            ok = false;
        }

        if (clearance < FlightSceneBuilder.BrazilClearanceMargin)
        {
            Debug.LogError($"[Sora] probe: two stretches come within {clearance:0} m of each " +
                           $"other, under the {FlightSceneBuilder.BrazilClearanceMargin:0} m margin");
            ok = false;
        }

        // ---- Start line, grid and rings ---------------------------------------
        Debug.Log($"[Sora] probe: start on a {course.StartStraightMetres:0} m straight, " +
                  $"{course.GridSlotCount} grid slots, {course.Rings.Length} boost rings");

        if (course.StartStraightMetres < 300f)
        {
            Debug.LogError($"[Sora] probe: the start line sits on a " +
                           $"{course.StartStraightMetres:0} m straight — too short to launch a grid");
            ok = false;
        }

        // Half a wingspan of the 20 m jet, so a slot never hangs a wingtip off the road.
        const float halfSpan = 8f;

        for (int slot = 0; slot < course.GridSlotCount; slot++)
        {
            Vector3 p = course.GridSlotPosition(slot);

            int near = 0;
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float dx = positions[i].x - p.x;
                float dz = positions[i].z - p.z;
                float sq = dx * dx + dz * dz;
                if (sq < best) { best = sq; near = i; }
            }

            Vector3 lateral = Vector3.Cross(Vector3.up, tangents[near]).normalized;
            float offset = Vector3.Dot(p - positions[near], lateral);
            float edge = offset >= 0f ? right[near] : left[near];

            if (Mathf.Abs(offset) + halfSpan >= edge)
            {
                Debug.LogError($"[Sora] probe: grid slot {slot} puts a wingtip off the road " +
                               $"({Mathf.Abs(offset) + halfSpan:0} m against a {edge:0} m edge)");
                ok = false;
            }
        }

        foreach (BoostRing ring in course.Rings)
        {
            if (ring.radius > course.roadWidth * 0.5f)
            {
                Debug.LogError($"[Sora] probe: a boost ring is wider than the road");
                ok = false;
            }

            if (!course.InsideCorridor(ring.centre, 0f))
            {
                Debug.LogError($"[Sora] probe: a boost ring sits outside the flyable corridor");
                ok = false;
            }
        }

        return ok;
    }
}
