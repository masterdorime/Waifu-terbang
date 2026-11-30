using UnityEditor;

using UnityEngine;
using UnityEngine.Rendering;

//-----------------------------------------------------------------------
// Author:  Colby-O
// File:    VNTGPipelineSetup.cs
//-----------------------------------------------------------------------
namespace ColbyO.VNTG.Editor
{
    public static class VNTGPipelineSetup
    {
        private const string Key = "VNTGPipelineSetup_Asked";

        [InitializeOnLoadMethod]
        private static void InitializeOnLoad()
        {
            EditorApplication.delayCall += CheckPipeline;
        }

        private static void CheckPipeline()
        {
            // SORA: DISABLED. This pack prompts to replace the project's global render
            // pipeline with its own VNTG_RPAsset, which references a renderer asset that
            // does not exist in our copy of the pack -> "Default Renderer is missing" and a
            // black Game view. Our renderer is Assets/Settings/PC_Renderer and VNTG's PSX/CRT
            // renderer features are added to it deliberately instead.
            //
            // Original behaviour retained below for reference only.
            return;
#pragma warning disable CS0162
            if (Application.isBatchMode)
                return;

            bool alreadySetup = EditorUserSettings.GetConfigValue(Key) == "true";

            if (alreadySetup)
                return;

            bool install = EditorUtility.DisplayDialog(
                "VNTG Render Pipeline Setup",
                "Would you like to switch to the included Render Pipeline asset.",
                "Assign Pipeline",
                "Not Now"
            );

            if (install) AssignPipeline();


            EditorUserSettings.SetConfigValue(Key, "true");
#pragma warning restore CS0162
        }

        private static void AssignPipeline()
        {
            string[] guids = AssetDatabase.FindAssets("t:RenderPipelineAsset");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                RenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(path);

                if (pipeline.name != "VNTG_RPAsset") continue;

                if (pipeline != null)
                {

                    Debug.Log(pipeline.name);
                    GraphicsSettings.defaultRenderPipeline = pipeline;
                    QualitySettings.renderPipeline = pipeline;

                    Debug.Log("VNTG Render Pipeline assigned successfully.");
                    return;
                }
            }

            Debug.LogError("No RenderPipelineAsset found in project.");
        }
    }
}