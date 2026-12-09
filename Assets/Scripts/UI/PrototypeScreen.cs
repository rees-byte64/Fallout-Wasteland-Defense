using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WastelandDefense.Combat;
using WastelandDefense.Core;
using WastelandDefense.Data;

namespace WastelandDefense.UI
{
    // Kept on the existing WorldMap and Gameplay scene roots.
    public sealed class PrototypeScreen : MonoBehaviour
    {
        private static readonly Color GreenPanel = new Color32(47, 71, 31, 255);
        private static readonly Color RustPanel = new Color32(88, 48, 36, 255);
        private static readonly string[] TowerLabels = { "Guard Post", "Ballistic", "Energy Pylon", "Mortar", "Cryo / Chem" };

        private RectTransform safe, resultPanel;
        private FieldArt art;
        private FieldCombatView view;
        private DataRegistry registry;
        private MapDefinition mission;
        private MegatonSimulation simulation;
        private TowerEntry[] towerChoices;
        private Button[] build;
        private Button startWave, upgrade, sell;
        private Text lives, caps, wave, context, waveCaption, upgradeCaption, sellCaption;
        private float accumulator;
        private int selected = -1, oldLives = -1, oldCaps = -1, oldWave = -1, oldTier = -1, oldSelected = -2;
        private bool oldActive;
        private MegatonSimulation.Outcome presented;

        private void Start()
        {
            registry = GameServices.Registry;
            if (registry == null)
            {
                SceneManager.LoadScene("Boot");
                return;
            }

            var canvas = FieldUi.CreateCanvas("Field Canvas");
            FieldUi.Image(canvas, "Chassis", FieldUi.Coal);
            safe = FieldUi.SafeFrame(canvas);
            try
            {
                if (SceneManager.GetActiveScene().name == "WorldMap")
                    new CampaignScreen(canvas, safe, registry.Maps);
                else
                {
                    int unlocked = CampaignProgress.LatestUnlocked(registry.Maps);
                    if (GameServices.MissionIndex < 0 || GameServices.MissionIndex > unlocked)
                    {
                        GameServices.MissionIndex = unlocked;
                        ReturnToCampaign();
                        return;
                    }
                    mission = registry.Maps[GameServices.MissionIndex];
                    art = new FieldArt(registry, mission);
                    CreateBattle();
                }
            }
            catch (InvalidOperationException error)
            {
                Debug.LogError(error.Message);
                ShowLoadStatus(safe, "FIELD ART UNAVAILABLE", true);
            }
        }

        private void OnDestroy()
        {
            view?.Dispose();
            art?.Dispose();
        }

        internal static void AddCover(RectTransform canvas, Texture2D picture)
        {
            FieldUi.Picture(canvas, "Settlement illustration", picture, AspectRatioFitter.AspectMode.EnvelopeParent);
            FieldUi.Child(canvas, "Title and footer shading").gameObject.AddComponent<FieldCoverShade>().raycastTarget = false;
        }

        internal static Text ShowLoadStatus(RectTransform safe, string caption, bool retry = false)
        {
            var plate = FieldUi.Plate(safe, "Loading status", FieldUi.Steel).rectTransform;
            plate.anchorMin = new Vector2(.09f, .05f);
            plate.anchorMax = new Vector2(.91f, .05f);
            plate.sizeDelta = new Vector2(0, retry ? 165 : 76);
            plate.anchoredPosition = new Vector2(0, retry ? 76 : 38);
            var text = FieldUi.Label(plate, "Status", caption, 22, FieldUi.Acid);
            FieldUi.Fill(text.rectTransform, 10, retry ? 82 : 6, 10, 6);
            if (retry)
            {
                var button = FieldUi.Button(plate, "Retry Load", "RETRY", GreenPanel, () => SceneManager.LoadScene("Boot"), out _);
                FieldUi.Fill((RectTransform)button.transform, 16, 12, 16, 72);
            }
            return text;
        }

        internal static void CreateTitle(RectTransform safe)
        {
            var title = FieldUi.Child(safe, "Game title");
            title.anchorMin = new Vector2(.06f, .76f);
            title.anchorMax = new Vector2(.94f, .95f);
            title.offsetMin = title.offsetMax = Vector2.zero;
            var series = FieldUi.Label(title, "Series", "F A L L O U T", 30, FieldUi.Acid);
            FitLabel(series, .71f, 1, 23, 32);
            var first = FieldUi.Label(title, "Title first line", "WASTELAND", 72, FieldUi.Paper);
            FitLabel(first, .33f, .78f, 38, 74);
            var second = FieldUi.Label(title, "Title second line", "DEFENSE", 66, FieldUi.Paper);
            FitLabel(second, 0, .42f, 34, 68);
        }

        private static void FitLabel(Text label, float bottom, float top, int min, int max)
        {
            label.rectTransform.anchorMin = new Vector2(0, bottom);
            label.rectTransform.anchorMax = new Vector2(1, top);
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = min;
            label.resizeTextMaxSize = max;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.07f, .045f, .03f, .86f);
            shadow.effectDistance = new Vector2(2, -3);
        }

        private void CreateBattle()
        {
            simulation = new MegatonSimulation(mission, registry.Enemies);
            towerChoices = Array.ConvertAll(FieldArt.TowerIds,
                id => Array.Find(registry.Towers.towers, tower => tower.id == id));
            var enclosure = FieldUi.Plate(safe, "Field casing", FieldUi.Steel);
            FieldUi.Fill(enclosure.rectTransform, 3, 4, 3, 3);
            var viewport = FieldUi.Child(safe, "Battlefield aperture");
            FieldUi.Fill(viewport, 10, 136, 10, 112);
            viewport.gameObject.AddComponent<RectMask2D>();
            FieldUi.Picture(viewport, "Recess lining", art.Deployment, AspectRatioFitter.AspectMode.EnvelopeParent)
                .color = new Color(.19f, .19f, .16f, 1);
            FieldUi.Image(viewport, "Recess shadow", new Color(.07f, .075f, .06f, .73f));
            view = new FieldCombatView(viewport, art, mission, simulation, SelectPad);
            CreateHeader();
            CreateDock();
            CreateResult();
            Canvas.ForceUpdateCanvases();
            view.Draw(0);
            Refresh();
        }

        private void CreateHeader()
        {
            var header = FieldUi.Plate(safe, "Mission HUD", FieldUi.Steel).rectTransform;
            Edge(header, true, 125);
            var title = FieldUi.Label(header, "Sector", mission.name.ToUpperInvariant(), 28, FieldUi.Paper, TextAnchor.MiddleLeft);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 15;
            title.resizeTextMaxSize = 28;
            FieldUi.Fill(title.rectTransform, 19, 62, 228, 8);
            var campaign = FieldUi.Button(header, "Campaign", "MAPS", FieldUi.Steel, ReturnToCampaign, out var mapsCaption);
            mapsCaption.fontSize = 16;
            FieldUi.Place((RectTransform)campaign.transform, 1, 1, 99, 53, -166, -32);
            var restart = FieldUi.Button(header, "Restart", "RESTART", FieldUi.Steel, Restart, out var restartText);
            restartText.fontSize = 16;
            var restartRect = (RectTransform)restart.transform;
            restartRect.anchorMin = restartRect.anchorMax = new Vector2(1, 1);
            restartRect.sizeDelta = new Vector2(100, 53);
            restartRect.anchoredPosition = new Vector2(-61, -32);
            var gauges = FieldUi.Child(header, "Gauges");
            FieldUi.Fill(gauges, 11, 8, 11, 62);
            lives = Gauge(gauges, 0, "LIVES", FieldUi.Alert);
            caps = Gauge(gauges, 1, "CAPS", FieldUi.Brass);
            wave = Gauge(gauges, 2, "WAVE", FieldUi.Acid);
        }

        private static Text Gauge(RectTransform parent, int slot, string title, Color valueColor)
        {
            var cell = FieldUi.Plate(parent, title, new Color32(35, 49, 30, 255)).rectTransform;
            Span(cell, slot, 3);
            var label = FieldUi.Label(cell, "Label", title, 15, FieldUi.Muted, TextAnchor.MiddleLeft);
            FieldUi.Fill(label.rectTransform, 13, 3, 72, 3);
            var value = FieldUi.Label(cell, title + " Value", "", 23, valueColor, TextAnchor.MiddleRight);
            FieldUi.Fill(value.rectTransform, 66, 3, 13, 3);
            return value;
        }

        private void CreateDock()
        {
            var dock = FieldUi.Plate(safe, "Action dock", FieldUi.Steel).rectTransform;
            Edge(dock, false, 150);
            context = FieldUi.Label(dock, "Pad status", "", 19, FieldUi.Paper, TextAnchor.MiddleLeft);
            FieldUi.Fill(context.rectTransform, 18, 111, 18, 6);
            var controls = FieldUi.Child(dock, "Controls");
            FieldUi.Fill(controls, 9, 8, 9, 42);
            build = new Button[towerChoices.Length];
            for (int i = 0; i < build.Length; i++)
            {
                int slot = i;
                var tower = towerChoices[i];
                build[i] = FieldUi.Button(controls, "Build " + tower.id, "", FieldUi.Steel, () => Build(slot), out var label);
                var rect = (RectTransform)build[i].transform;
                Span(rect, i, build.Length + 1);
                var tint = tower.slowPercent > 0 ? new Color(.65f, .94f, 1f) :
                    tower.splashRadius > 0 ? new Color(1f, .76f, .52f) : Color.white;
                var thumb = FieldUi.Image(rect, "Blueprint", tint, art.Tower(tower.assetId, 1));
                FieldUi.Fill(thumb.rectTransform, 10, 43, 10, 7);
                label.text = TowerLabels[i];
                label.fontSize = 17;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 13;
                label.resizeTextMaxSize = 17;
                FieldUi.Fill(label.rectTransform, 4, 22, 4, 53);
                var cost = FieldUi.Label(rect, "Cost", tower.cost + " CAPS", 14, FieldUi.Brass);
                FieldUi.Fill(cost.rectTransform, 6, 5, 6, 78);
            }
            upgrade = FieldUi.Button(controls, "Upgrade", "", GreenPanel, Upgrade, out upgradeCaption);
            Span((RectTransform)upgrade.transform, 0, 3);
            sell = FieldUi.Button(controls, "Sell", "", RustPanel, Sell, out sellCaption);
            Span((RectTransform)sell.transform, 1, 3);
            startWave = FieldUi.Button(controls, "Start Wave", "START\nWAVE", GreenPanel, StartWave, out waveCaption);
            waveCaption.color = FieldUi.Acid;
            Span((RectTransform)startWave.transform, build.Length, build.Length + 1);
        }

        private void CreateResult()
        {
            resultPanel = FieldUi.Child(safe, "Match Result");
            var dim = FieldUi.Image(resultPanel, "Result dimmer", new Color(.07f, .08f, .06f, .68f));
            dim.raycastTarget = true;
            resultPanel.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (simulation == null || view == null)
                return;
            float delta = Mathf.Min(Time.deltaTime, .1f);
            accumulator += delta;
            while (accumulator >= .05f)
            {
                simulation.Step(.05f);
                accumulator -= .05f;
            }
            view.Draw(delta);
            Refresh();
        }

        private void Refresh()
        {
            var pad = selected < 0 ? null : simulation.pads[selected];
            int tier = pad?.tier ?? 0;
            bool ready = simulation.Result == MegatonSimulation.Outcome.Playing;
            if (simulation.Lives != oldLives)
            {
                oldLives = simulation.Lives;
                lives.text = oldLives + "/" + mission.lives;
            }
            bool capsChanged = simulation.Caps != oldCaps;
            if (capsChanged)
            {
                oldCaps = simulation.Caps;
                caps.text = oldCaps.ToString();
            }
            if (simulation.Wave != oldWave || simulation.WaveActive != oldActive)
            {
                oldWave = simulation.Wave;
                oldActive = simulation.WaveActive;
                wave.text = oldWave + "/" + mission.waves.Length;
                waveCaption.text = oldActive
                    ? simulation.ClosedLane >= 0 ? "BRIDGE\nCLOSED" : "WAVE\nACTIVE"
                    : oldWave == mission.waves.Length - 1 && mission.lanes.Length > 1 ? "START\nBOSS WAVE" : "START\nWAVE";
                waveCaption.fontSize = waveCaption.text.Length > 12 ? 19 : 24;
            }
            startWave.interactable = ready && !oldActive && oldWave < mission.waves.Length;
            bool selectionChanged = oldSelected != selected || oldTier != tier;
            if (selectionChanged || capsChanged)
            {
                oldSelected = selected;
                oldTier = tier;
                bool built = pad?.tower != null;
                Span((RectTransform)startWave.transform, built ? 2 : build.Length, built ? 3 : build.Length + 1);
                for (int i = 0; i < build.Length; i++)
                {
                    build[i].gameObject.SetActive(!built);
                    build[i].interactable = ready && pad != null && oldCaps >= towerChoices[i].cost;
                }
                upgrade.gameObject.SetActive(built);
                sell.gameObject.SetActive(built);
                upgrade.interactable = ready && built && tier == 1 && oldCaps >= pad.UpgradeCost;
                sell.interactable = ready && built;
                if (built)
                {
                    upgradeCaption.text = tier == 1 ? "UPGRADE\n" + pad.UpgradeCost + " CAPS" : "MAX TIER";
                    sellCaption.text = "SELL\n+" + pad.SellRefund + " CAPS";
                }
                string role = built && pad.tower.splashRadius > 0 ? "  /  SPLASH" :
                    built && pad.tower.slowPercent > 0 ? "  /  SLOWS" : "";
                context.text = built ? pad.tower.name.ToUpperInvariant() + (tier == 1 ? "  /  TIER I" : "  /  TIER II") + role
                    : selected < 0 ? "TAP A FOUNDATION TO BUILD" : "FOUNDATION " + (selected + 1) + "  /  CHOOSE A TOWER";
                if (selectionChanged)
                    view.Select(selected);
            }
            if (simulation.Result != presented)
            {
                presented = simulation.Result;
                PresentResult();
            }
        }

        private void PresentResult()
        {
            bool win = presented == MegatonSimulation.Outcome.Victory;
            Color accent = win ? FieldUi.Acid : FieldUi.Alert;
            resultPanel.gameObject.SetActive(true);
            var plate = FieldUi.Plate(resultPanel, "Outcome Card", FieldUi.Steel).rectTransform;
            plate.anchorMin = new Vector2(.08f, .5f);
            plate.anchorMax = new Vector2(.92f, .5f);
            plate.sizeDelta = new Vector2(0, 290);
            plate.anchoredPosition = Vector2.zero;
            var status = FieldUi.Label(plate, "Outcome", win ? "V I C T O R Y" : "D E F E A T", 21, accent);
            FieldUi.Fill(status.rectTransform, 12, 231, 12, 18);
            var heading = FieldUi.Label(plate, "Headline", win ? "THE GATE HELD" : "THE GATE FELL", 44, FieldUi.Paper);
            FieldUi.Fill(heading.rectTransform, 10, 151, 10, 60);
            int stars = win ? CampaignProgress.RecordClear(mission, simulation.Lives) : 0;
            var detail = FieldUi.Label(plate, "Summary", win ? simulation.Lives + " lives saved  /  " + stars + "/3 stars" :
                "The defense fell in wave " + simulation.Wave + ".", 21, FieldUi.Muted);
            FieldUi.Fill(detail.rectTransform, 12, 106, 12, 128);
            var actions = FieldUi.Child(plate, "Outcome Actions");
            FieldUi.Fill(actions, 14, 16, 14, 191);
            var replay = FieldUi.Button(actions, "Play Again", "PLAY AGAIN", FieldUi.Steel, Restart, out var retryLabel);
            retryLabel.fontSize = 21;
            Span((RectTransform)replay.transform, 0, 2);
            bool hasNext = win && GameServices.MissionIndex + 1 < registry.Maps.Length;
            var onward = FieldUi.Button(actions, hasNext ? "Next Mission" : "Return to Campaign",
                hasNext ? "NEXT MISSION" : "CAMPAIGN", win ? GreenPanel : RustPanel, () =>
                {
                    if (hasNext) GameServices.MissionIndex++;
                    ReturnToCampaign();
                }, out var onwardLabel);
            onwardLabel.fontSize = 21;
            Span((RectTransform)onward.transform, 1, 2);
        }

        private void SelectPad(int index)
        {
            if (simulation.Result != MegatonSimulation.Outcome.Playing)
                return;
            selected = selected == index ? -1 : index;
            Refresh();
        }

        private void Build(int slot)
        {
            if (simulation.Build(selected, towerChoices[slot]))
                Refresh();
        }

        private void Upgrade()
        {
            if (simulation.Upgrade(selected)) Refresh();
        }

        private void Sell()
        {
            if (simulation.Sell(selected)) Refresh();
        }

        private void StartWave()
        {
            if (simulation.StartWave()) Refresh();
        }

        private static void Restart() => SceneManager.LoadScene("Gameplay");
        private static void ReturnToCampaign() => SceneManager.LoadScene("WorldMap");

        private static void Edge(RectTransform rect, bool top, float height)
        {
            rect.anchorMin = new Vector2(0, top ? 1 : 0);
            rect.anchorMax = new Vector2(1, top ? 1 : 0);
            rect.sizeDelta = new Vector2(-12, height);
            rect.anchoredPosition = new Vector2(0, (height * .5f + 4) * (top ? -1 : 1));
        }

        private static void Span(RectTransform rect, float slot, int count, float span = 1)
        {
            rect.anchorMin = new Vector2(slot / count, 0);
            rect.anchorMax = new Vector2((slot + span) / count, 1);
            rect.offsetMin = new Vector2(3, 0);
            rect.offsetMax = new Vector2(-3, 0);
        }
    }
}
