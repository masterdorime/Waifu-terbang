using UnityEditor;
using UnityEngine;

namespace Sora.UI.EditorTools
{
    /// <summary>
    /// Verifies the glTFast package resolves and the Innerscene GLBs import as scene assets.
    /// Run with -executeMethod Sora.UI.EditorTools.GltfImportSmoke.Run -quit.
    /// </summary>
    public static class GltfImportSmoke
    {
        const string HangarPath = "Assets/_Project/UI/Models/TevyHangarFlat.glb";
        const string JetPath = "Assets/_Project/UI/Models/MiG35.glb";
        const string PilotPath = "Assets/_Project/UI/Models/Canti/scene.gltf";

        [MenuItem("Sora/UI/Check GLB Imports")]
        public static void Run()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Report(HangarPath);
            Report(JetPath);
            Report(PilotPath);
        }

        static void Report(string path)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(path);
            if (all == null || all.Length == 0)
            {
                Debug.LogError("[GltfSmoke] No assets at " + path);
                return;
            }

            Debug.Log("[GltfSmoke] " + path + " assets=" + all.Length);
            foreach (var asset in all)
            {
                if (asset == null) continue;
                Debug.Log("[GltfSmoke]   " + asset.GetType().FullName + " :: " + asset.name);
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Debug.Log("[GltfSmoke] " + path + " prefab=" + (prefab != null) +
                      (prefab != null ? " children=" + prefab.transform.childCount : string.Empty));
        }
    }
}
