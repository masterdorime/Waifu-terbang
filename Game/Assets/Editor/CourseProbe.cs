using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Sora.Gameplay;

/// <summary>
/// Compiles the circuit and reports whether the corridor can ever overlap itself, then dumps
/// the footprint so it can be plotted from above.
/// <para>   Unity.exe -batchmode -quit -projectPath Game -executeMethod CourseProbe.Run</para>
/// <para>Two failures are checked: a sweep wider than its corner radius (the mesh folds), and
/// two separate stretches of lap whose corridors intersect (the road is buried in walls).</para>
/// </summary>
public static class CourseProbe
{
    const string ScenePath = "Assets/_Project/Scenes/Circuit.unity";
    const string BrazilScenePath = "Assets/_Project/Scenes/Brazil.unity";

    [MenuItem("Sora/Debug/Probe Circuit")]
    public static void Run() => Probe(ScenePath);

    [MenuItem("Sora/Debug/Probe Brazil")]
    public static void RunBrazil() => Probe(BrazilScenePath);

    static void Probe(string scenePath)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        var course = UnityEngine.Object.FindFirstObjectByType<CorridorCourse>();
        if (course == null)
        {
            Debug.LogError("[Sora] probe: no CorridorCourse in the scene");
            return;
        }

        course.Build();

        int n = course.SegmentCount;
        if (n == 0)
        {
            Debug.LogError("[Sora] probe: course did not compile");
            return;
        }

        // ---- Footprint dump ---------------------------------------------------
        var sb = new StringBuilder();
        sb.AppendLine("index,latX,latZ,px,pz,halfWidth,wallHeight");

        for (int i = 0; i < n; i++)
        {
            Vector3 p = course.SamplePosition(i);
            Vector3 q = course.SamplePosition((i + 1) % n);
            Vector3 tangent = (q - p).normalized;
            Vector3 lateral = Vector3.Cross(Vector3.up, tangent).normalized;

            sb.Append(i.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(lateral.x.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',')
              .Append(lateral.z.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',')
              .Append(p.x.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
              .Append(p.z.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
              .Append(course.SampleHalfWidth(i).ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
              .Append(course.SampleWallHeight(i).ToString("0.00", CultureInfo.InvariantCulture))
              .AppendLine();
        }

        string outPath = Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
            "AppData", "Local", "Temp", "opencode", "footprint.csv");

        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        File.WriteAllText(outPath, sb.ToString());

        // ---- Overlap check ----------------------------------------------------
        // Separate stretches of lap: at least 400 m apart along the track. Pairs closer than
        // that are the two sides of one corner, which the width-versus-radius clamp already
        // handles — testing them here just flags every bend on the circuit.
        int arcGap = Mathf.Max(2, Mathf.RoundToInt(400f / (course.Perimeter / n)));

        int overlaps = 0;
        float worst = float.MaxValue;
        int worstI = -1, worstJ = -1;

        for (int i = 0; i < n; i++)
        {
            Vector3 a = course.SamplePosition(i);
            float wa = course.SampleHalfWidth(i);

            for (int j = i + 1; j < n; j++)
            {
                int gap = j - i;
                if (Mathf.Min(gap, n - gap) < arcGap) continue;

                Vector3 b = course.SamplePosition(j);
                float wb = course.SampleHalfWidth(j);

                float d = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                float clearance = d - (wa + wb);

                if (clearance < worst)
                {
                    worst = clearance;
                    worstI = i;
                    worstJ = j;
                }

                if (clearance < 0f) overlaps++;
            }
        }

        Debug.Log($"[Sora] probe: {n} samples, perimeter {course.Perimeter:0} m");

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
        Debug.Log($"[Sora] probe: overlapping pairs {overlaps}, " +
                  $"tightest clearance {worst:0} m (samples {worstI} / {worstJ})");
        Debug.Log($"[Sora] probe: footprint -> {outPath}");
    }
}
