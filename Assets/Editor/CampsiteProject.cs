using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CampsiteProject
{
    public const string MainScene = "Assets/NightParkDigitalTwin.unity";
    static string OpenedKey => "Campsite.Opened." + Application.dataPath;

    static CampsiteProject() { EditorApplication.delayCall += OpenOnFirstImport; }

    static void OpenOnFirstImport()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        { EditorApplication.delayCall += OpenOnFirstImport; return; }
        if (EditorPrefs.GetBool(OpenedKey, false)) return;
        // Never replace unsaved work when upgrading an existing checkout.
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) return;
        if (!File.Exists(MainScene)) return;
        EditorSceneManager.OpenScene(MainScene);
        EditorPrefs.SetBool(OpenedKey, true);
    }

    [MenuItem("Campsite/Open Game Scene", priority = 0)]
    public static void OpenGame()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(MainScene);
    }

    [MenuItem("Campsite/Build Windows Game", priority = 10)]
    public static void BuildWindows()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
        {
            EditorUtility.DisplayDialog("Windows support required", "Install Windows Build Support for Unity 6000.6.0f1 in Unity Hub, or build this project on your Windows PC.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        // A unique directory prevents old builds or unrelated files entering the release ZIP.
        string folder = Path.GetFullPath("Builds/Campsite-Windows-" + System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { MainScene },
            locationPathName = Path.Combine(folder, "Campsite.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Windows build failed. See the Unity Console for details.");
        File.Copy("PLAYER_README.txt", Path.Combine(folder, "START_HERE.txt"));
        string archive = folder + ".zip";
        ZipFile.CreateFromDirectory(folder, archive, System.IO.Compression.CompressionLevel.Optimal, true);
        Debug.Log("Windows game packaged: " + archive);
        EditorUtility.RevealInFinder(archive);
    }
}
