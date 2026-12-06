using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Reports what an imported aircraft model actually is: bounds, axis lengths, material and mesh
/// weight. Run before wiring a new model into the scene so the scale and facing are decisions,
/// not guesses.
/// </summary>
public static class ModelProbe
{
    const string Path = "Assets/_Project/Art/Models/SukhoiSu57.fbx";

    [MenuItem("Sora/Debug/Probe Jet")]
    public static void Run()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
        if (prefab == null)
        {
            Debug.LogError($"[Sora] jet: no asset at {Path}");
            return;
        }

        var instance = Object.Instantiate(prefab);
        var renderers = instance.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogError("[Sora] jet: no renderers in the model");
            Object.DestroyImmediate(instance);
            return;
        }

        Bounds bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);

        var sb = new StringBuilder();
        sb.AppendLine($"[Sora] jet bounds: size {bounds.size.ToString("0.00")} " +
                      $"centre {bounds.center.ToString("0.00")} " +
                      $"min {bounds.min.ToString("0.00")} max {bounds.max.ToString("0.00")}");
        sb.AppendLine($"[Sora] jet axes: x {bounds.size.x:0.00}  y {bounds.size.y:0.00}  z {bounds.size.z:0.00}");

        int verts = 0, tris = 0;
        foreach (var mf in instance.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            verts += mf.sharedMesh.vertexCount;
            tris += mf.sharedMesh.triangles.Length / 3;
        }

        sb.AppendLine($"[Sora] jet geometry: {renderers.Length} renderers, {verts} verts, {tris} tris, " +
                      $"skinned {instance.GetComponentsInChildren<SkinnedMeshRenderer>().Length}, " +
                      $"animators {instance.GetComponentsInChildren<Animator>().Length}");

        var seen = new System.Collections.Generic.HashSet<string>();
        foreach (var r in renderers)
        {
            foreach (var m in r.sharedMaterials)
            {
                string key = m == null ? "null" : $"{m.name} ({m.shader.name})";
                if (!seen.Add(key)) continue;

                string colour = "no colour";
                if (m != null && m.HasProperty("_BaseColor"))
                {
                    Color c = m.GetColor("_BaseColor");
                    colour = $"rgb {c.r:0.00},{c.g:0.00},{c.b:0.00}";
                }
                sb.AppendLine($"[Sora] jet material: {key} — {colour}");
            }
        }

        Debug.Log(sb.ToString());
        Object.DestroyImmediate(instance);
    }
}
