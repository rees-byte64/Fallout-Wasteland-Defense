using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System;
using System.IO;

public static class BuildPrototype
{
    public static void Windows()
    {
        Build("Build/Windows/WastelandDefense.exe", BuildTarget.StandaloneWindows64);
    }

    public static void Android()
    {
        ConfigurePortraitIcons();
        EditorUserBuildSettings.buildAppBundle = false;
        Build("Build/Android/WastelandDefense.apk", BuildTarget.Android);
    }

    public static void ConfigurePortraitIcons()
    {
        const string iconPath = "Assets/Art/Brand/launcher.png";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
        if (texture == null)
            throw new InvalidOperationException("Missing launcher artwork at " + iconPath);
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { texture }, IconKind.Application);
        foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var icon in icons)
            {
                if (icon.maxLayerCount == 1)
                    icon.SetTexture(texture);
                else
                    icon.SetTextures(new[] { texture, texture });
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }
        AssetDatabase.SaveAssets();
    }

    private static void Build(string output, BuildTarget target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var scenes = new[] { "Assets/Scenes/Boot.unity", "Assets/Scenes/WorldMap.unity", "Assets/Scenes/Gameplay.unity" };
        var report = BuildPipeline.BuildPlayer(scenes, output, target, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception(target + " build failed: " + report.summary.result);
    }
}
