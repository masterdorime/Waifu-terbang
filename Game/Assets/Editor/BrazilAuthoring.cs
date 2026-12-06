using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Sora.Sim;

/// <summary>
/// Fits the Brazil control polygon so every corner can hold the road.
/// <para>   Unity.exe -batchmode -quit -projectPath Game -executeMethod BrazilAuthoring.Fit</para>
/// <para>The source trace is never edited. Spikes (out-and-back reversals that no fillet can
/// ever fit) are dropped, then any corner that still cannot reach the radius floor is dropped
/// too, until the path is legal. The result is written to BrazilLayoutFitted.cs, which is
/// what the scene builder reads.</para>
/// </summary>
public static class BrazilAuthoring
{
    const string OutputPath = "Assets/Editor/BrazilLayoutFitted.cs";

    [MenuItem("Sora/Authoring/Fit Brazil Layout")]
    public static void Fit()
    {
        var nodes = new List<Vector2>(BrazilLayout.Waypoints);
        var heights = new List<float>(BrazilLayout.Heights);

        var dropped = new List<string>();

        for (int i = nodes.Count - 1; i >= 0; i--)
        {
            if (!IsSpike(nodes, i)) continue;
            dropped.Add($"node {i} (spike)");
            nodes.RemoveAt(i);
            heights.RemoveAt(i);
        }

        CoursePath.Path path = null;

        for (int pass = 0; pass < 4; pass++)
        {
            path = Fit(ref nodes, ref heights, dropped);
            if (path == null)
            {
                Debug.LogError("[Sora] authoring: the layout did not converge on a legal path");
                return;
            }

            // Fillets shorten the lap and scaling the polygon buys the leg length that lets the
            // corners keep their radius and the stretches keep their distance, so the scale
            // step fixes the lap length and the pinches together.
            float scale = FlightSceneBuilder.BrazilTargetLap / path.perimeter;
            if (Mathf.Abs(path.perimeter - FlightSceneBuilder.BrazilTargetLap) < 200f) break;

            for (int i = 0; i < nodes.Count; i++) nodes[i] *= scale;
            for (int i = 0; i < heights.Count; i++) heights[i] *= scale;

            Debug.Log($"[Sora] authoring: scaled x{scale:0.000} toward " +
                      $"{FlightSceneBuilder.BrazilTargetLap:0} m");
        }

        CourseEdges.Build(path.curvature, FlightSceneBuilder.BrazilRoadWidth,
                          FlightSceneBuilder.BrazilInnerClearance,
                          FlightSceneBuilder.BrazilMinSide,
                          FlightSceneBuilder.BrazilEdgeSmoothing,
                          path.spacing, out float[] left, out float[] right);

        float clearance = CourseClearance.Worst(path.positions, path.tangents, left, right,
                                                path.perimeter, 250f, out int ca, out int cb);

        float minSide = float.MaxValue;
        for (int i = 0; i < left.Length; i++)
            minSide = Mathf.Min(minSide, Mathf.Min(left[i], right[i]));

        Debug.Log($"[Sora] authoring: {nodes.Count} nodes kept, {dropped.Count} dropped");
        foreach (string d in dropped) Debug.Log($"[Sora] authoring: dropped {d}");
        Debug.Log($"[Sora] authoring: perimeter {path.perimeter:0} m, " +
                  $"min corner radius {path.minRadius:0.0} m, narrowest side {minSide:0.0} m, " +
                  $"tightest clearance {clearance:0} m (samples {ca} / {cb})");

        if (clearance < FlightSceneBuilder.BrazilClearanceMargin)
            Debug.LogError($"[Sora] authoring: two stretches come within {clearance:0} m of " +
                           $"each other, under the {FlightSceneBuilder.BrazilClearanceMargin:0} m " +
                           "margin — the layout needs re-authoring around that pinch");

        Write(nodes, heights);
        AssetDatabase.Refresh();
    }

    /// <summary>
    /// Drops corners until every one of them can reach the radius floor, and returns the
    /// resulting path. Null if it never converges.
    /// </summary>
    static CoursePath.Path Fit(ref List<Vector2> nodes, ref List<float> heights,
                               List<string> dropped)
    {
        for (int guard = 0; guard < 400; guard++)
        {
            CoursePath.Path path = CoursePath.Build(nodes.ToArray(), heights.ToArray(), null,
                                                    FlightSceneBuilder.BrazilMinRadius,
                                                    FlightSceneBuilder.BrazilMaxRadius,
                                                    FlightSceneBuilder.BrazilSampleSpacing);

            if (path.tooTight.Length == 0) return path;

            CoursePath.TightCorner worst = path.tooTight[0];
            foreach (CoursePath.TightCorner t in path.tooTight)
                if (t.radius < worst.radius) worst = t;

            dropped.Add($"node {worst.node} (radius {worst.radius:0.0} m on a " +
                        $"{worst.turnDeg:0} degree turn)");
            nodes.RemoveAt(worst.node);
            heights.RemoveAt(worst.node);
        }

        return null;
    }

    /// <summary>
    /// A node the path doubles back on: a hard reversal where skipping the node shortens the
    /// path by a third or more. No fillet can ever fit a reversal, so it has to go.
    /// </summary>
    static bool IsSpike(List<Vector2> nodes, int i)
    {
        int n = nodes.Count;
        Vector2 a = nodes[(i - 1 + n) % n];
        Vector2 b = nodes[i];
        Vector2 c = nodes[(i + 1) % n];

        Vector2 d1 = b - a;
        Vector2 d2 = c - b;
        float l1 = d1.magnitude;
        float l2 = d2.magnitude;
        if (l1 < 1e-3f || l2 < 1e-3f) return true;

        float cross = d1.x * d2.y - d1.y * d2.x;
        float dot = d1.x * d2.x + d1.y * d2.y;
        float turn = Mathf.Atan2(Mathf.Abs(cross), dot) * Mathf.Rad2Deg;

        float saving = 1f - Vector2.Distance(a, c) / (l1 + l2);
        return turn > 100f && saving > 0.35f;
    }

    static void Write(List<Vector2> nodes, List<float> heights)
    {
        var sb = new StringBuilder();
        sb.AppendLine("using UnityEngine;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine("/// GENERATED by Sora/Authoring/Fit Brazil Layout. Do not edit by hand — edit");
        sb.AppendLine("/// BrazilLayout (the source trace) and run the fitter again.");
        sb.AppendLine("/// <para>The source trace with its spikes and its un-flyable corners removed, so");
        sb.AppendLine("/// every corner can hold the road width.</para>");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("public static class BrazilLayoutFitted");
        sb.AppendLine("{");
        sb.AppendLine("    public static readonly Vector2[] Waypoints =");
        sb.AppendLine("    {");

        for (int i = 0; i < nodes.Count; i++)
            sb.AppendLine("        new Vector2(" +
                          nodes[i].x.ToString("0.0", CultureInfo.InvariantCulture) + "f, " +
                          nodes[i].y.ToString("0.0", CultureInfo.InvariantCulture) + "f),");

        sb.AppendLine("    };");
        sb.AppendLine();
        sb.AppendLine("    public static readonly float[] Heights =");
        sb.AppendLine("    {");

        for (int i = 0; i < heights.Count; i++)
        {
            string h = heights[i].ToString("0.0", CultureInfo.InvariantCulture);
            sb.AppendLine("        " + h + "f,");
        }

        sb.AppendLine("    };");
        sb.AppendLine("}");

        File.WriteAllText(OutputPath, sb.ToString());
        Debug.Log($"[Sora] authoring: wrote {OutputPath}");
    }
}
