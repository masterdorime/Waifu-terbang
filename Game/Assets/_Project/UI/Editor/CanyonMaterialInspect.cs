using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Sora.UI.EditorTools
{
    public static class CanyonMaterialInspect
    {
        [MenuItem("Sora/UI/Inspect Canyon Materials")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/CanyonHeatBlockout.unity");

            var hangar = GameObject.Find("Hangar");
            if (hangar != null)
            {
                foreach (var renderer in hangar.GetComponentsInChildren<Renderer>(true))
                {
                    var mat = renderer.sharedMaterial;
                    if (mat == null)
                    {
                        Debug.Log("[CanyonMat] " + renderer.name + " :: no material");
                        continue;
                    }

                    string tex = "none";
                    if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null)
                        tex = mat.GetTexture("_BaseMap").name;
                    else if (mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null)
                        tex = mat.GetTexture("_MainTex").name;

                    var texProps = mat.GetTexturePropertyNames(); var assigned = ""; foreach (var tp in texProps) { var t = mat.GetTexture(tp); if (t != null) assigned += tp + "=" + t.name + "; "; } Debug.Log("[CanyonTex] " + renderer.name + " :: " + assigned); Debug.Log("[CanyonMat] " + renderer.name + " :: " + mat.name +
                              " shader=" + mat.shader.name + " tex=" + tex +
                              " color=" + (mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white));
                }
            }

            foreach (var name in new[] { "Bay Opening", "Desert Floor", "Wet Apron" })
            {
                var go = GameObject.Find(name);
                if (go == null) { Debug.Log("[CanyonMat] missing " + name); continue; }
                var renderer = go.GetComponent<Renderer>();
                var mat = renderer != null ? renderer.sharedMaterial : null;
                Debug.Log("[CanyonMat] " + name + " mat=" + (mat != null ? mat.name : "null") +
                          " shader=" + (mat != null ? mat.shader.name : "null") +
                          " color=" + (mat != null && mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor").ToString() : "?"));
            }
        }
    }
}
