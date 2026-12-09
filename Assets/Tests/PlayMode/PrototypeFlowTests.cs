using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using WastelandDefense.Combat;
using WastelandDefense.Core;
using WastelandDefense.Data;
using WastelandDefense.UI;

public class PrototypeFlowTests
{
    private static readonly string[] MissionIds =
    {
        "map_01_megaton", "map_02_rivet_city", "map_03_jefferson_memorial", "map_04_goodsprings",
        "map_05_novac", "map_06_hoover_dam", "map_07_camp_mccarran"
    };
    private const string PrefPrefix = "WastelandDefense.Campaign.BestStars.";
    private int[] previousProgress;

    [SetUp]
    public void IsolateCampaignProgress()
    {
        previousProgress = new int[MissionIds.Length];
        for (int i = 0; i < MissionIds.Length; i++)
        {
            previousProgress[i] = PlayerPrefs.GetInt(PrefPrefix + MissionIds[i], -1);
            PlayerPrefs.DeleteKey(PrefPrefix + MissionIds[i]);
        }
    }

    [TearDown]
    public void RestoreCampaignProgress()
    {
        for (int i = 0; i < MissionIds.Length; i++)
        {
            string key = PrefPrefix + MissionIds[i];
            if (previousProgress[i] < 0) PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetInt(key, previousProgress[i]);
        }
        PlayerPrefs.Save();
    }

    [UnityTest]
    public IEnumerator RivetCitySupportsSplitAndChokeDefense() => CheckCampaignLevel(1,
        "B2 G3 E5 E4 E6 U3 U4 E1 U6 U2 U1 U5", 17,
        "E6 E5 U5 E2 U6 E1 B4 U1 U2 E3 U4 U3", 20, "boss_mirelurk_king");

    [UnityTest]
    public IEnumerator MemorialSupportsSplitAndChokeDefense() => CheckCampaignLevel(2,
        "B1 B6 E8 G7 U6 E5 U1 U8 E4 E2 U2 E3 U3 U4 U7 U5", 20,
        "E8 E7 U8 U7 E6 E5 U6 E4 U4 U5 E3 E1 U3 U1 E2 U2", 20, "boss_behemoth");

    [UnityTest]
    public IEnumerator GoodspringsSupportsSplitAndChokeDefense() => CheckCampaignLevel(3,
        "G3 B4 E6 E5 B2 G8 U3 U6 E1 U2 U1 U5 U8 U4 E7 U7", 20,
        "E5 E8 U5 B6 G3 G2 U2 E1 U8 E7 U6 E4 U4 U3 U1 U7", 20, "boss_powder_ganger_demolisher");

    [UnityTest] public IEnumerator NovacCampaignVictory() => CheckNewMission(4, "M7 E5 M4|G3 G6|M1 U3|B2 U6 U2|C8 U8|U7 U4|U5|U1||", "boss_deathclaw_matriarch");
    [UnityTest] public IEnumerator HooverDamCampaignVictory() => CheckNewMission(5, "B2 E6 M3 M7|C1|C8 G5|M4 U4|U6 U7|U3 U1 U2|U8||U5|", "boss_legate_lanius");
    [UnityTest] public IEnumerator CampMccarranCampaignVictory() => CheckNewMission(6, "C8 E7 M5 B4|M6|E1 U8|C3 U4|M2 U5||U7 U1 U3 U6||U2|", "boss_enclave_commander");

    private IEnumerator CheckNewMission(int index, string plan, string boss)
    {
        for (int i = 0; i < index; i++)
            CampaignProgress.RecordClear(new MapDefinition { id = MissionIds[i] }, 20);
        float previousTimeScale = Time.timeScale;
        Time.timeScale = 0;
        try
        {
            yield return OpenScene("Boot", "WorldMap");
            var map = GameServices.Registry.Maps[index];
            Assert.That(GameServices.MissionIndex, Is.EqualTo(index));
            yield return Click("Deploy");
            yield return WaitForScene("Gameplay");
            AssertMissionView(map);
            var sim = CurrentSimulation();
            var stages = plan.Split('|');
            bool bossKilled = false;
            int selected = -1;
            var routes = new HashSet<int>();
            sim.CombatFeedback += hit => { if (hit.Target.definition.id == boss && hit.Fatal && hit.Kind != MegatonSimulation.FeedbackKind.Breach) bossKilled = true; };
            for (int wave = 0; wave < map.waves.Length; wave++)
            {
                foreach (string order in stages[wave].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    int pad = int.Parse(order.Substring(1)) - 1;
                    if (selected != pad) { yield return Click("Build Pad " + (pad + 1)); selected = pad; }
                    string id = order[0] == 'G' ? "tower_guard_post" : order[0] == 'B' ? "tower_ballistic" :
                        order[0] == 'E' ? "tower_energy" : order[0] == 'M' ? "tower_explosive" : "tower_cryo_chem";
                    int before = sim.Caps;
                    yield return Click(order[0] == 'U' ? "Upgrade" : "Build " + id);
                    Assert.That(sim.Caps, Is.LessThan(before), order);
                }
                yield return Click("Start Wave");
                int closed = string.IsNullOrEmpty(map.waves[wave].closedLane) ? -1 : System.Array.FindIndex(map.lanes, lane => lane.name == map.waves[wave].closedLane);
                Assert.That(sim.ClosedLane, Is.EqualTo(closed));
                for (int tick = 0; tick < 5000 && sim.WaveActive && sim.Result == MegatonSimulation.Outcome.Playing; tick++)
                {
                    sim.Step(.05f);
                    foreach (var enemy in sim.enemies)
                        if (enemy.active) { routes.Add(enemy.lane); Assert.That(enemy.lane, Is.Not.EqualTo(closed)); }
                }
                yield return null;
                Assert.That(sim.Result, Is.Not.EqualTo(MegatonSimulation.Outcome.Defeat), map.name + " wave " + (wave + 1));
            }
            Assert.That(routes, Is.EquivalentTo(new[] { 0, 1 }));
            Assert.That(bossKilled, Is.True);
            Assert.That(sim.Result, Is.EqualTo(MegatonSimulation.Outcome.Victory));
            Assert.That(Label("Headline"), Is.EqualTo("THE GATE HELD"));
            TestContext.WriteLine(map.name + " victory: " + sim.Lives + " lives");
        }
        finally { Time.timeScale = previousTimeScale; }
    }

    private IEnumerator CheckCampaignLevel(int index, string split, int splitLives, string choke, int chokeLives, string boss)
    {
        for (int i = 0; i < index; i++)
            CampaignProgress.RecordClear(new MapDefinition { id = MissionIds[i] }, 20);

        float previousTimeScale = Time.timeScale;
        Time.timeScale = 0;
        try
        {
            yield return OpenScene("Boot", "WorldMap");
            var maps = GameServices.Registry.Maps;
            var map = maps[index];
            Assert.That(GameServices.MissionIndex, Is.EqualTo(index));
            Assert.That(map.id, Is.EqualTo(MissionIds[index]));
            Assert.That(Label("Mission"), Is.EqualTo(map.name.ToUpperInvariant()));
            Assert.That(map.waves.Length, Is.EqualTo(10));

            yield return Click("Deploy");
            yield return WaitForScene("Gameplay");
            AssertMissionView(map);
            var undefended = CurrentSimulation();
            for (int i = 0; i < map.waves.Length && undefended.Result == MegatonSimulation.Outcome.Playing; i++)
            {
                yield return Click("Start Wave");
                FinishWave(undefended);
                yield return null;
            }
            Assert.That(Label("Headline"), Is.EqualTo("THE GATE FELL"));
            Assert.That(CampaignProgress.Stars(map), Is.Zero);
            TestContext.WriteLine(map.name + " / No defense / Defeat on wave " + undefended.Wave);
            if (index < maps.Length - 1)
            {
                yield return Click("Return to Campaign");
                yield return WaitForScene("WorldMap");
                yield return Click("Select " + maps[index + 1].id);
                Assert.That(GameObject.Find("Deploy").GetComponent<Button>().interactable, Is.False);
                yield return Click("Select " + map.id);
                yield return Click("Deploy");
                yield return WaitForScene("Gameplay");
            }
            else
            {
                yield return Click("Play Again");
                yield return WaitForScene("Gameplay");
            }

            yield return WinWithStrategy(map, "Split defense", split, splitLives, boss);
            if (index < maps.Length - 1)
            {
                yield return Click("Next Mission");
                yield return WaitForScene("WorldMap");
                Assert.That(Label("Mission"), Is.EqualTo(maps[index + 1].name.ToUpperInvariant()));
                Assert.That(GameObject.Find("Deploy").GetComponent<Button>().interactable, Is.True);
                yield return OpenScene("Boot", "WorldMap");
                Assert.That(Label("Mission"), Is.EqualTo(maps[index + 1].name.ToUpperInvariant()));
                yield return Click("Select " + map.id);
                yield return Click("Deploy");
                yield return WaitForScene("Gameplay");
            }
            else
            {
                yield return Click("Play Again");
                yield return WaitForScene("Gameplay");
            }

            yield return WinWithStrategy(map, "Shared choke", choke, chokeLives, boss);
            Assert.That(CampaignProgress.Stars(map), Is.EqualTo(3));
        }
        finally
        {
            Time.timeScale = previousTimeScale;
        }
    }

    private static void AssertMissionView(MapDefinition map)
    {
        var board = GameObject.Find("Battlefield Art").GetComponent<RawImage>();
        Assert.That(board.texture.name, Is.EqualTo(map.assetId));
        Assert.That(board.raycastTarget, Is.False);
        Assert.That(Label("LIVES Value"), Is.EqualTo("20/20"));
        Assert.That(Label("WAVE Value"), Is.EqualTo("0/10"));
    }

    private static IEnumerator OpenScene(string request, string expected)
    {
        SceneManager.LoadScene(request);
        yield return WaitForScene(expected);
    }

    private static IEnumerator WaitForScene(string expected)
    {
        yield return null;
        float deadline = Time.realtimeSinceStartup + 20;
        while (SceneManager.GetActiveScene().name != expected && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(expected));
        yield return null;
    }

    private static IEnumerator WinWithStrategy(MapDefinition map, string strategy, string plan, int expectedLives, string boss)
    {
        AssertMissionView(map);
        var sim = CurrentSimulation();
        var registry = GameServices.Registry;
        var orders = plan.Split(' ');
        int next = 0, selected = -1, closures = 0, bossCount = 0;
        var history = new List<int>();
        var routes = new HashSet<int>();
        bool bossAlive = false;
        bool bossKilled = false;
        sim.CombatFeedback += feedback =>
        {
            if (feedback.Target.definition.id == boss && feedback.Fatal &&
                (feedback.Kind == MegatonSimulation.FeedbackKind.TowerHit || feedback.Kind == MegatonSimulation.FeedbackKind.GuardHit))
                bossKilled = true;
        };

        for (int wave = 0; wave < map.waves.Length; wave++)
        {
            while (next < orders.Length)
            {
                string order = orders[next];
                char action = order[0];
                int pad = int.Parse(order.Substring(1)) - 1;
                int towerIndex = action == 'G' ? 0 : action == 'B' ? 1 : 2;
                int cost = action == 'U' ? sim.pads[pad].UpgradeCost : registry.Towers.towers[towerIndex].cost;
                if (sim.Caps < cost) break;
                if (selected != pad)
                {
                    yield return Click("Build Pad " + (pad + 1));
                    selected = pad;
                }
                int caps = sim.Caps;
                yield return Click(action == 'U' ? "Upgrade" : "Build " + registry.Towers.towers[towerIndex].id);
                Assert.That(sim.Caps, Is.EqualTo(caps - cost), map.name + " purchase " + order);
                next++;
            }

            yield return Click("Start Wave");
            Assert.That(sim.Wave, Is.EqualTo(wave + 1));
            bool expectedClosure = !string.IsNullOrEmpty(map.waves[wave].closedLane);
            if (expectedClosure)
            {
                closures++;
                Assert.That(sim.ClosedLane, Is.EqualTo(0));
                yield return null;
                Assert.That(Label("Closure Sign"), Is.EqualTo("BRIDGE CLOSED"));
            }
            for (int tick = 0; tick < 5000 && sim.WaveActive && sim.Result == MegatonSimulation.Outcome.Playing; tick++)
            {
                sim.Step(.05f);
                bool foundBoss = false;
                foreach (var enemy in sim.enemies)
                {
                    if (!enemy.active) continue;
                    routes.Add(enemy.lane);
                    if (expectedClosure)
                        Assert.That(enemy.lane, Is.Not.EqualTo(0));
                    if (enemy.definition.id == boss) foundBoss = true;
                }
                if (!bossAlive && foundBoss)
                {
                    bossCount++;
                    yield return null;
                    bool drewBoss = false;
                    for (int slot = 0; slot < sim.enemies.Length; slot++)
                    {
                        if (!sim.enemies[slot].active || sim.enemies[slot].definition.id != boss) continue;
                        var body = GameObject.Find("Enemy " + slot).transform.Find("Sprite").GetComponent<Image>();
                        drewBoss = body.sprite != null;
                        break;
                    }
                    Assert.That(drewBoss, Is.True, boss + " presentation");
                }
                bossAlive = foundBoss;
            }
            history.Add(sim.Lives);
            yield return null;
            Assert.That(sim.Result, Is.Not.EqualTo(MegatonSimulation.Outcome.Defeat), map.name + " / " + strategy);
        }

        Assert.That(routes, Is.EquivalentTo(new[] { 0, 1 }));
        Assert.That(bossCount, Is.EqualTo(1));
        Assert.That(bossKilled, Is.True);
        Assert.That(closures, Is.EqualTo(map.id == "map_02_rivet_city" ? 2 : 0));
        Assert.That(sim.Result, Is.EqualTo(MegatonSimulation.Outcome.Victory));
        Assert.That(sim.Lives, Is.EqualTo(expectedLives));
        Assert.That(Label("Headline"), Is.EqualTo("THE GATE HELD"));
        TestContext.WriteLine(map.name + " / " + strategy + " / Victory " + sim.Lives + "/20 / Per wave " +
            string.Join(",", history) + " / " + plan);
    }

    [UnityTest]
    public IEnumerator PortraitMatchSupportsBuildingVictoryDefeatAndReplay()
    {
        GameServices.Registry = null;
        SceneManager.LoadScene("Boot");
        float deadline = Time.realtimeSinceStartup + 20;
        while (SceneManager.GetActiveScene().name != "WorldMap" && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("WorldMap"));
        yield return null;
        yield return Click("Deploy");
        yield return null;
        yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Gameplay"));
        Assert.That(Label("LIVES Value"), Is.EqualTo("20/20"));
        Assert.That(Label("CAPS Value"), Is.EqualTo("300"));
        var board = GameObject.Find("Battlefield Art").GetComponent<RawImage>();
        Assert.That(board.texture, Is.Not.Null);
        Assert.That(board.raycastTarget, Is.False);
        Assert.That(GameObject.Find("Build tower_ballistic").GetComponent<Button>().interactable, Is.False);

        yield return Click("Build Pad 3");
        yield return Click("Build tower_ballistic");
        Assert.That(Label("CAPS Value"), Is.EqualTo("220"));
        yield return null;
        yield return Click("Upgrade");
        Assert.That(Label("Pad status"), Does.EndWith("TIER II"));
        yield return Click("Sell");
        Assert.That(Label("CAPS Value"), Is.EqualTo("220"));
        yield return Click("Restart");
        yield return null;
        yield return null;

        yield return Click("Build Pad 5");
        yield return Click("Build tower_energy");
        yield return Click("Build Pad 3");
        yield return Click("Build tower_ballistic");
        yield return Click("Build Pad 2");
        yield return Click("Build tower_guard_post");
        yield return Click("Start Wave");
        Assert.That(Label("WAVE Value"), Is.EqualTo("1/3"));
        Assert.That(GameObject.Find("Start Wave").GetComponent<Button>().interactable, Is.False);
        var simulation = CurrentSimulation();
        simulation.Step(.05f);
        yield return null;
        var sprite = GameObject.Find("Enemy 0").transform.Find("Sprite").GetComponent<Image>();
        Assert.That(sprite.sprite, Is.Not.Null);
        FinishWave(simulation);
        yield return null;

        yield return Click("Build Pad 1");
        yield return null;
        yield return Click("Build tower_energy");
        yield return Click("Start Wave");
        FinishWave(simulation);
        yield return null;

        yield return Click("Build Pad 2");
        yield return null;
        yield return Click("Upgrade");
        yield return Click("Start Wave");
        FinishWave(simulation);
        yield return null;
        Assert.That(Label("Headline"), Is.EqualTo("THE GATE HELD"));
        yield return Click("Play Again");
        yield return null;
        yield return null;

        simulation = CurrentSimulation();
        for (int i = 0; i < 3 && simulation.Result == MegatonSimulation.Outcome.Playing; i++)
        {
            yield return Click("Start Wave");
            FinishWave(simulation);
            yield return null;
        }
        Assert.That(Label("Headline"), Is.EqualTo("THE GATE FELL"));
        yield return Click("Play Again");
        yield return null;
        yield return null;
        Assert.That(Label("LIVES Value"), Is.EqualTo("20/20"));
        Assert.That(Label("CAPS Value"), Is.EqualTo("300"));
        Assert.That(Label("WAVE Value"), Is.EqualTo("0/3"));
    }

    private static string Label(string name)
    {
        var go = GameObject.Find(name);
        Assert.That(go, Is.Not.Null, name);
        return go.GetComponent<Text>().text;
    }

    private static IEnumerator Click(string name)
    {
        // A newly enabled control receives its raycast depth on the next frame.
        yield return null;
        Canvas.ForceUpdateCanvases();
        var target = GameObject.Find(name);
        Assert.That(target, Is.Not.Null, name);
        Assert.That(target.GetComponent<Button>().interactable, Is.True, name);
        var rect = (RectTransform)target.transform;
        var data = new PointerEventData(EventSystem.current)
        {
            button = PointerEventData.InputButton.Left,
            position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
        };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        Assert.That(hits, Is.Not.Empty, name);
        var clicked = ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, data, ExecuteEvents.pointerClickHandler);
        Assert.That(clicked, Is.SameAs(target), name);
    }

    private static MegatonSimulation CurrentSimulation()
    {
        var field = typeof(PrototypeScreen).GetField("simulation", BindingFlags.NonPublic | BindingFlags.Instance);
        return (MegatonSimulation)field.GetValue(Object.FindAnyObjectByType<PrototypeScreen>());
    }

    private static void FinishWave(MegatonSimulation simulation)
    {
        for (int tick = 0; tick < 4000 && simulation.WaveActive && simulation.Result == MegatonSimulation.Outcome.Playing; tick++)
            simulation.Step(.05f);
    }
}
