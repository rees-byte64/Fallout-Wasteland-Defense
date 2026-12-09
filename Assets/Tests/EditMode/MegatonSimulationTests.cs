using NUnit.Framework;
using System.IO;
using UnityEngine;
using WastelandDefense.Combat;
using WastelandDefense.Data;

public class MegatonSimulationTests
{
    private EnemyEntry enemy; private EnemyCatalog catalog; private MapDefinition map; private TowerEntry gun;
    [SetUp] public void Setup()
    {
        enemy=new EnemyEntry { id="enemy", maxHealth=40, speed=1, meleeDamage=10, bounty=10, ballistic=.5f, energy=1.5f, explosive=1 };
        catalog=new EnemyCatalog { enemies=new[] { enemy } };
        map=new MapDefinition { startingCaps=100, lives=20, waves=new[] { new WaveEntry { spawns=new[] { new SpawnEntry { enemyId="enemy", count=1 } } } } };
        gun=new TowerEntry { id="tower_ballistic", cost=50, damage=20, cooldown=.2f, range=20, damageType="Ballistic" };
    }
    [Test] public void DamageRespectsTypeAndMinimum() { Assert.That(DamageResolver.Resolve(20,"Ballistic",enemy), Is.EqualTo(10)); Assert.That(DamageResolver.Resolve(20,"Energy",enemy), Is.EqualTo(30)); Assert.That(DamageResolver.Resolve(0,"True",enemy), Is.EqualTo(1)); }
    [Test] public void TurretKillsWaveAndAwardsVictory() { var sim=new MegatonSimulation(map,catalog); Assert.That(sim.Build(0,gun),Is.True); sim.StartWave(); for(int i=0;i<100 && sim.Result==MegatonSimulation.Outcome.Playing;i++) sim.Step(.1f); Assert.That(sim.Result,Is.EqualTo(MegatonSimulation.Outcome.Victory)); Assert.That(sim.Caps,Is.EqualTo(60)); }
    [Test] public void LeakedEnemiesConsumeLives() { map.lives=1; var sim=new MegatonSimulation(map,catalog); sim.StartWave(); for(int i=0;i<200 && sim.Result==MegatonSimulation.Outcome.Playing;i++) sim.Step(.1f); Assert.That(sim.Result,Is.EqualTo(MegatonSimulation.Outcome.Defeat)); }
    [Test] public void SellingRefundsAndClearsPad() { var sim=new MegatonSimulation(map,catalog); sim.Build(0,gun); Assert.That(sim.Sell(0),Is.True); Assert.That(sim.Caps,Is.EqualTo(75)); Assert.That(sim.pads[0].tower,Is.Null); }
    [Test] public void RebuiltGuardDoesNotInheritPreviousCombatState()
    {
        var sim = new MegatonSimulation(map, catalog);
        var guard = new TowerEntry { id="tower_guard_post", cost=20 };
        sim.Build(0, guard);
        sim.pads[0].guardAttackTimer = .9f;
        sim.pads[0].engaged = 2;
        sim.Sell(0);
        sim.Build(0, guard);
        Assert.That(sim.pads[0].guardAttackTimer, Is.Zero);
        Assert.That(sim.pads[0].engaged, Is.Zero);
    }
    [Test] public void SlowExpiresPartwayThroughMovementStep()
    {
        var sim = new MegatonSimulation(map, catalog);
        var target = sim.enemies[0];
        target.active = true; target.definition = enemy; target.health = 40;
        target.slowTimer = .05f; target.slowMultiplier = .5f;
        sim.Step(.1f);
        Assert.That(target.progress, Is.EqualTo(.075f).Within(.0001f));
        Assert.That(target.slowTimer, Is.Zero);
    }
    [Test] public void MortarSplashDamagesOnlyNearbyEnemiesOnSameLane()
    {
        map.lanes = new[] { new LaneDefinition { length=11.5f }, new LaneDefinition { length=11.5f } };
        var sim = new MegatonSimulation(map, catalog);
        var mortar = new TowerEntry { id="tower_explosive", cost=20, damage=10, damageType="Explosive", range=20, cooldown=1, splashRadius=.8f };
        sim.Build(0, mortar);
        for (int i=0; i<4; i++) { sim.enemies[i].active=true; sim.enemies[i].definition=enemy; sim.enemies[i].health=40; }
        sim.enemies[0].progress=3; sim.enemies[1].progress=2.4f; sim.enemies[2].progress=1;
        sim.enemies[3].progress=3; sim.enemies[3].lane=1;
        sim.Step(.05f);
        Assert.That(sim.enemies[0].health, Is.EqualTo(30));
        Assert.That(sim.enemies[1].health, Is.EqualTo(30));
        Assert.That(sim.enemies[2].health, Is.EqualTo(40));
        Assert.That(sim.enemies[3].health, Is.EqualTo(40));
    }
    [Test] public void GuardHoldsEnemyAtChoke() { var sim=new MegatonSimulation(map,catalog); var guard=new TowerEntry { id="tower_guard_post",cost=50 }; sim.Build(0,guard); sim.StartWave(); for(int i=0;i<22;i++) sim.Step(.1f); Assert.That(sim.enemies[0].active, Is.True); Assert.That(sim.enemies[0].progress, Is.LessThan(2.2)); }
    [Test]
    public void CombatFeedbackReportsResolvedDamageAndActualTarget()
    {
        var sim = new MegatonSimulation(map, catalog);
        MegatonSimulation.Feedback last = default;
        int hits = 0;
        sim.CombatFeedback += feedback => { last = feedback; hits++; };
        Assert.That(sim.Build(0, gun), Is.True);
        Assert.That(sim.StartWave(), Is.True);
        sim.Step(.05f);
        Assert.That(hits, Is.EqualTo(1));
        Assert.That(last.Kind, Is.EqualTo(MegatonSimulation.FeedbackKind.TowerHit));
        Assert.That(last.Source, Is.SameAs(sim.pads[0]));
        Assert.That(last.Target, Is.SameAs(sim.enemies[0]));
        Assert.That(last.Amount, Is.EqualTo(10));
        Assert.That(last.Target.health, Is.EqualTo(30));
        Assert.That(last.Fatal, Is.False);
        for (int i = 0; i < 30 && sim.WaveActive; i++)
            sim.Step(.05f);
        Assert.That(hits, Is.EqualTo(4));
        Assert.That(last.Fatal, Is.True);
        Assert.That(sim.Result, Is.EqualTo(MegatonSimulation.Outcome.Victory));
    }

    [Test] public void GuardOnlyBlocksTwoEnemies()
    {
        var sim=new MegatonSimulation(map,catalog); sim.Build(0,new TowerEntry { id="tower_guard_post",cost=50 });
        for (int i=0;i<3;i++) { sim.enemies[i].active=true; sim.enemies[i].definition=enemy; sim.enemies[i].health=100; sim.enemies[i].progress=1.8f; }
        sim.Step(.1f);
        Assert.That(sim.enemies[0].progress,Is.EqualTo(1.8f)); Assert.That(sim.enemies[1].progress,Is.EqualTo(1.8f)); Assert.That(sim.enemies[2].progress,Is.GreaterThan(1.8f));
    }
    [Test] public void UpgradingADeadGuardDoesNotReviveItEarly()
    {
        var sim=new MegatonSimulation(map,catalog); sim.Build(0,new TowerEntry { id="tower_guard_post",cost=20 });
        sim.pads[0].guardHealth=0; sim.pads[0].guardRespawn=5;
        Assert.That(sim.Upgrade(0),Is.True); Assert.That(sim.pads[0].guardHealth,Is.EqualTo(0));
    }
    [Test] public void BossLeakCanEndMission()
    {
        enemy.leakDamage=20; var sim=new MegatonSimulation(map,catalog); sim.enemies[0].active=true; sim.enemies[0].definition=enemy; sim.enemies[0].progress=11.49f; sim.Step(.1f);
        Assert.That(sim.Result, Is.EqualTo(MegatonSimulation.Outcome.Defeat));
    }
    [Test] public void ShippedMegatonCanBeWonWithMixedTowers()
    {
        string root=Path.Combine(Application.streamingAssetsPath,"Data");
        var actualMap=JsonUtility.FromJson<MapDefinition>(File.ReadAllText(Path.Combine(root,"Maps/map_01_megaton.json")));
        var actualEnemies=JsonUtility.FromJson<EnemyCatalog>(File.ReadAllText(Path.Combine(root,"Enemies.json")));
        var towers=JsonUtility.FromJson<TowerCatalog>(File.ReadAllText(Path.Combine(root,"Towers.json")));
        TowerEntry Find(string id) => System.Array.Find(towers.towers,t=>t.id==id);
        var sim=new MegatonSimulation(actualMap,actualEnemies);
        Assert.That(sim.Build(4,Find("tower_energy")),Is.True);
        Assert.That(sim.Build(2,Find("tower_ballistic")),Is.True);
        Assert.That(sim.Build(1,Find("tower_guard_post")),Is.True);
        for(int wave=0;wave<3;wave++)
        {
            if(wave==1) Assert.That(sim.Build(0,Find("tower_energy")),Is.True);
            if(wave==2) Assert.That(sim.Upgrade(1),Is.True);
            Assert.That(sim.StartWave(),Is.True);
            for(int tick=0;tick<4000 && sim.WaveActive && sim.Result==MegatonSimulation.Outcome.Playing;tick++) sim.Step(.05f);
        }
        Assert.That(sim.Result,Is.EqualTo(MegatonSimulation.Outcome.Victory));
    }
}
