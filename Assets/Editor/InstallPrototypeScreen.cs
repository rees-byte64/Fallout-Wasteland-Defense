using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WastelandDefense.UI;

public static class InstallPrototypeScreen
{
    public static void Install()
    {
        foreach (var name in new[] { "WorldMap", "Gameplay" })
        {
            var path = "Assets/Scenes/" + name + ".unity";
            var scene = EditorSceneManager.OpenScene(path);
            if (Object.FindAnyObjectByType<PrototypeScreen>() == null) new GameObject("Prototype Screen").AddComponent<PrototypeScreen>();
            EditorSceneManager.SaveScene(scene);
        }
    }
}
