using System.IO;
using NUnit.Framework;
using UnityEngine;
using WastelandDefense.Data;

public class DataValidationTests
{
    private static T Read<T>(string name) => JsonUtility.FromJson<T>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Data", name)));
    private AssetCatalog assets; private TowerCatalog towers; private EnemyCatalog enemies; private HeroCatalog heroes;
    private UpgradeCatalog upgrades; private AudioCatalog audio; private MapDefinition map;
    [SetUp] public void Setup()
    {
        assets=Read<AssetCatalog>("AssetManifest.json"); towers=Read<TowerCatalog>("Towers.json"); enemies=Read<EnemyCatalog>("Enemies.json");
        heroes=Read<HeroCatalog>("Heroes.json"); upgrades=Read<UpgradeCatalog>("Upgrades.json"); audio=Read<AudioCatalog>("AudioCatalog.json"); map=Read<MapDefinition>("Maps/map_01_megaton.json");
    }
    private string Validate() => DataRegistry.Validate(assets,towers,enemies,heroes,upgrades,audio,map);
    [Test] public void CatalogsAndReferencesAreValid() { Assert.That(Validate(), Is.Null); }
    [Test] public void UnknownWaveEnemyIsRejected() { map.waves[0].spawns[0].enemyId="missing"; Assert.That(Validate(), Is.Not.Null); }
    [Test] public void MissingBranchAssetIsRejected() { towers.towers[0].branches[0]="missing"; Assert.That(Validate(), Is.Not.Null); }
    [Test] public void DuplicateEnemyIsRejected() { enemies.enemies[1].id=enemies.enemies[0].id; Assert.That(Validate(), Is.Not.Null); }
    [Test] public void WrongAssetCategoryIsRejected() { towers.towers[0].assetId=enemies.enemies[0].assetId; Assert.That(Validate(), Is.Not.Null); }
    [Test] public void UnknownDamageTypeIsRejected() { towers.towers[0].damageType="Magic"; Assert.That(Validate(), Is.Not.Null); }
    [Test] public void NullUpgradeIsRejected() { upgrades.categories[0]=null; Assert.That(Validate(), Is.Not.Null); }
    [Test] public void NullAudioIsRejected() { audio.clips[0]=null; Assert.That(Validate(), Is.Not.Null); }
    [Test] public void InvalidHealthIsRejected() { enemies.enemies[0].maxHealth=0; Assert.That(Validate(), Is.Not.Null); }
    [Test]
    public void WaveCannotSpawnOnItsClosedRoute()
    {
        map = Read<MapDefinition>("Maps/map_02_rivet_city.json");
        var closure = map.waves[3];
        Assert.That(closure.closedLane, Is.EqualTo("Bridge"));
        closure.spawns[0].lane = 0;
        Assert.That(Validate(), Is.EqualTo("Invalid wave enemy or route"));
    }

    [Test]
    public void FoundationCoverageMustMatchTheRouteDefinitions()
    {
        map = Read<MapDefinition>("Maps/map_03_jefferson_memorial.json");
        map.foundations[0].coverage = new[] { 1f };
        Assert.That(Validate(), Is.EqualTo("Invalid foundation"));
    }
}
