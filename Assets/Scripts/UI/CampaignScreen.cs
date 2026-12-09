using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WastelandDefense.Core;
using WastelandDefense.Data;

namespace WastelandDefense.UI
{
    internal sealed class CampaignScreen
    {
        private static readonly Color ActivePanel = new Color32(47, 71, 31, 255);
        private readonly MapDefinition[] maps;
        private readonly int unlocked;
        private readonly RawImage cover;
        private readonly Text region, name, briefing, deployCaption;
        private readonly Button deploy;
        private readonly Button[] picks;

        public CampaignScreen(RectTransform canvas, RectTransform safe, MapDefinition[] maps)
        {
            this.maps = maps;
            unlocked = CampaignProgress.LatestUnlocked(maps);
            int index = Mathf.Clamp(GameServices.MissionIndex, 0, maps.Length - 1);
            cover = FieldUi.Picture(canvas, "Settlement illustration", FieldArt.LoadMissionPreview(maps[index]),
                AspectRatioFitter.AspectMode.EnvelopeParent);
            FieldUi.Child(canvas, "Title and footer shading").gameObject.AddComponent<FieldCoverShade>().raycastTarget = false;
            safe.SetAsLastSibling();
            PrototypeScreen.CreateTitle(safe);

            var panel = FieldUi.Plate(safe, "Campaign missions", FieldUi.Steel).rectTransform;
            panel.anchorMin = new Vector2(.045f, 0);
            panel.anchorMax = new Vector2(.955f, 0);
            panel.anchoredPosition = new Vector2(0, 173);
            panel.sizeDelta = new Vector2(0, 320);
            region = FieldUi.Label(panel, "District", "", 16, FieldUi.Brass);
            FieldUi.Fill(region.rectTransform, 9, 279, 9, 8);
            name = FieldUi.Label(panel, "Mission", "", 35, FieldUi.Paper);
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 23;
            name.resizeTextMaxSize = 35;
            FieldUi.Fill(name.rectTransform, 8, 224, 8, 34);
            briefing = FieldUi.Label(panel, "Mission objective", "", 19, FieldUi.Muted);
            FieldUi.Fill(briefing.rectTransform, 24, 169, 24, 87);

            var route = FieldUi.Child(panel, "Campaign route");
            FieldUi.Fill(route, 12, 86, 12, 152);
            picks = new Button[maps.Length];
            for (int i = 0; i < maps.Length; i++)
            {
                int slot = i;
                string title = (string.IsNullOrEmpty(maps[i].shortName) ? maps[i].name : maps[i].shortName).ToUpperInvariant();
                string caption = (i + 1).ToString("00") + "\n" + title;
                picks[i] = FieldUi.Button(route, "Select " + maps[i].id, caption, FieldUi.Steel, () => Select(slot), out var label);
                label.fontSize = 16;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = 16;
                label.color = i <= unlocked ? FieldUi.Paper : FieldUi.Muted;
                var rect = (RectTransform)picks[i].transform;
                rect.anchorMin = new Vector2(i / (float)maps.Length, 0);
                rect.anchorMax = new Vector2((i + 1f) / maps.Length, 1);
                rect.offsetMin = new Vector2(2, 0);
                rect.offsetMax = new Vector2(-2, 0);
            }
            deploy = FieldUi.Button(panel, "Deploy", "", ActivePanel, Deploy, out deployCaption);
            deployCaption.color = FieldUi.Acid;
            deployCaption.fontSize = 24;
            deployCaption.resizeTextForBestFit = true;
            deployCaption.resizeTextMinSize = 15;
            deployCaption.resizeTextMaxSize = 24;
            FieldUi.Fill((RectTransform)deploy.transform, 16, 12, 16, 242);
            Select(index);
        }

        private void Select(int index)
        {
            var map = maps[index];
            GameServices.MissionIndex = index;
            var image = FieldArt.LoadMissionPreview(map);
            cover.texture = image;
            cover.GetComponent<AspectRatioFitter>().aspectRatio = (float)image.width / image.height;

            int stars = CampaignProgress.Stars(map);
            region.text = map.region.ToUpperInvariant() + (stars > 0 ? "  /  BEST " + stars + "/3 STARS" : "");
            name.text = map.name.ToUpperInvariant();
            briefing.text = map.briefing + "  " + map.waves.Length + " waves.";
            deploy.interactable = index <= unlocked;
            deployCaption.text = deploy.interactable ? "DEPLOY TO " + name.text : "CLEAR " + maps[index - 1].name.ToUpperInvariant();
            for (int i = 0; i < picks.Length; i++)
            {
                var plate = (FieldPlate)picks[i].targetGraphic;
                plate.color = i == index ? i <= unlocked ? ActivePanel : new Color32(77, 55, 44, 255) : FieldUi.Steel;
            }
        }

        private void Deploy()
        {
            if (GameServices.MissionIndex <= unlocked)
                SceneManager.LoadScene("Gameplay");
        }
    }
}

