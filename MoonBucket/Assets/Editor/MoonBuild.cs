using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MoonBuild
{
    const string Scene = "Assets/Clearing.unity";
    public static void Setup()
    {
        PlayerSettings.companyName = "Pond Magic";
        PlayerSettings.productName = "The Moon Is In A Bucket";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1152;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.runInBackground = true;
        PlayerSettings.forceSingleInstance = false;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        if (!System.IO.File.Exists(Scene))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Scene);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene,true) };
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Moon/Build Windows")]
    public static void Windows()
    {
        Setup();
        var report=BuildPipeline.BuildPlayer(new[]{Scene},"Build/MoonBucket.exe", BuildTarget.StandaloneWindows64,BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new System.Exception(report.summary.result.ToString());
    }
}
