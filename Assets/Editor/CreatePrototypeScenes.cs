using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.SceneManagement;
using WastelandDefense.Core;

public static class CreatePrototypeScenes
{
    public static void Create()
    {
        string[] names = { "Boot", "WorldMap", "Gameplay" };
        PlayerSettings.productName = "Fallout Wasteland Defense";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        foreach (string name in names)
        {
            if (System.IO.File.Exists("Assets/Scenes/" + name + ".unity")) continue;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (name == "Boot") new GameObject("Boot").AddComponent<Boot>();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/" + name + ".unity");
        }
        EditorBuildSettings.scenes = System.Array.ConvertAll(names, name => new EditorBuildSettingsScene("Assets/Scenes/" + name + ".unity", true));
        AssetDatabase.SaveAssets();
    }
}
