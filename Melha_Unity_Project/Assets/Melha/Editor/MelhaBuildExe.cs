using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Menu: Melha > Build Windows EXE. Writes ../Melha_Game/Melha.exe next to the project folder.</summary>
public static class MelhaBuildExe
{
    [MenuItem("Melha/Build Windows EXE")]
    public static void Build()
    {
        PlayerSettings.productName = "Melha"; PlayerSettings.companyName = "Abdul"; PlayerSettings.bundleVersion = "2.0";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.defaultIsNativeResolution = true; PlayerSettings.runInBackground = false;
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Melha/UI/icon.png"); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Melha_Game")); Directory.CreateDirectory(dir);
        var scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
        var rep = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = Path.Combine(dir, "Melha.exe"), target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
        Debug.Log($"Melha: exe build {rep.summary.result}, {rep.summary.totalSize / 1048576} MB, errors {rep.summary.totalErrors}, {rep.summary.outputPath}");
    }
}
