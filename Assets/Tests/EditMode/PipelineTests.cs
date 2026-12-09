using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WastelandDefense.Data;

public class PipelineTests
{
    [Serializable] private class Descriptor { public string id; public int frameWidth, frameHeight, fps; }
    [Test] public void EveryAnimatedAssetHasMatchingSheetAndDescriptor()
    {
        var catalog = JsonUtility.FromJson<AssetCatalog>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Data/AssetManifest.json")));
        foreach (var item in catalog.assets)
        {
            if (item.frameSize == 0) continue;
            string stem = Path.Combine(Application.dataPath, "Art/Sprites", item.category, item.id + "_sheet");
            Assert.That(File.Exists(stem + ".png"), Is.True, item.id);
            Assert.That(File.Exists(stem + ".json"), Is.True, item.id);
            var info = JsonUtility.FromJson<Descriptor>(File.ReadAllText(stem + ".json"));
            Assert.That(info.id, Is.EqualTo(item.id));
            Assert.That(info.frameWidth, Is.EqualTo(item.frameSize));
            Assert.That(info.frameHeight, Is.EqualTo(item.frameSize));
            Assert.That(info.fps, Is.EqualTo(12));
            byte[] bytes = File.ReadAllBytes(stem + ".png");
            Assert.That(bytes.Length, Is.GreaterThan(24), item.id);
            int width = ReadBigEndian(bytes, 16), height = ReadBigEndian(bytes, 20);
            Assert.That(width, Is.EqualTo(item.frameSize * 6), item.id);
            Assert.That(height, Is.EqualTo(item.frameSize * 4), item.id);
        }
    }
    private static int ReadBigEndian(byte[] bytes, int offset) => (bytes[offset] << 24) | (bytes[offset+1] << 16) | (bytes[offset+2] << 8) | bytes[offset+3];
    [UnityTest] public IEnumerator RegistryLoadsStreamingAssets()
    {
        var registry = new DataRegistry();
        yield return registry.Load();
        Assert.That(registry.Error, Is.Null);
        Assert.That(registry.Megaton.id, Is.EqualTo("map_01_megaton"));
        Assert.That(Array.ConvertAll(registry.Maps, map => map.id), Is.EqualTo(new[]
        {
            "map_01_megaton", "map_02_rivet_city", "map_03_jefferson_memorial", "map_04_goodsprings",
            "map_05_novac", "map_06_hoover_dam", "map_07_camp_mccarran"
        }));
        foreach (var map in registry.Maps)
            Assert.That(Resources.Load<Texture2D>("Art/Portrait/" + map.assetId), Is.Not.Null, map.name);
    }
}
