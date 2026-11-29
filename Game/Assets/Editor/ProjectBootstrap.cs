using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

/// <summary>
/// Headless project setup. Run via:
///   Unity.exe -batchmode -nographics -projectPath Game -executeMethod ProjectBootstrap.InstallPackages
/// </summary>
public static class ProjectBootstrap
{
    const string SplinesPackage = "com.unity.splines";

    static AddRequest _add;

    [MenuItem("Sora/Bootstrap/Install Packages")]
    public static void InstallPackages()
    {
        Debug.Log("[Sora] Installing packages...");
        _add = Client.Add(SplinesPackage);
        EditorApplication.update += WaitForInstall;
    }

    static void WaitForInstall()
    {
        if (_add == null || !_add.IsCompleted) return;

        EditorApplication.update -= WaitForInstall;

        if (_add.Status == StatusCode.Success)
            Debug.Log($"[Sora] Installed {_add.Result.packageId}");
        else
            Debug.LogError($"[Sora] Package install failed: {_add.Error?.message}");

        if (Application.isBatchMode)
            EditorApplication.Exit(_add.Status == StatusCode.Success ? 0 : 1);
    }

    [MenuItem("Sora/Bootstrap/Configure Project")]
    public static void ConfigureProject()
    {
        PlayerSettings.companyName = "Sora";
        PlayerSettings.productName = "Sora Circuit GP";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.runInBackground = true;

        Debug.Log("[Sora] Project configured: linear colour, 1920x1080, runInBackground");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    /// <summary>Batch-mode entry point: install, then configure.</summary>
    [MenuItem("Sora/Bootstrap/Full Setup")]
    public static void FullSetup()
    {
        InstallPackages();
    }

    static bool HasArg(string flag) => System.Environment.GetCommandLineArgs().Contains(flag);
}
