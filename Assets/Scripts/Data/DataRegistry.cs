using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace WastelandDefense.Data
{
    [Serializable] public class AssetEntry { public string id, category; public int frameSize; public bool cutout; }
    [Serializable] public class AssetCatalog { public AssetEntry[] assets; }
    [Serializable] public class TowerEntry { public string id, name, damageType, assetId; public int cost; public float damage, cooldown, range, splashRadius, slowPercent, slowDuration; public string[] branches; }
    [Serializable] public class TowerCatalog { public TowerEntry[] towers; }
    [Serializable] public class EnemyEntry { public string id, name, assetId; public float maxHealth, speed, meleeDamage; public int bounty, leakDamage; public float ballistic = -1, energy = -1, explosive = -1; public bool boss; }
    [Serializable] public class EnemyCatalog { public EnemyEntry[] enemies; }
    [Serializable] public class HeroEntry { public string id, name, ability, assetId; }
    [Serializable] public class HeroCatalog { public HeroEntry[] heroes; }
    [Serializable] public class CategoryEntry { public string id, name; }
    [Serializable] public class UpgradeCatalog { public CategoryEntry[] categories; }
    [Serializable] public class AudioEntry { public string id, fallback; }
    [Serializable] public class AudioCatalog { public AudioEntry[] clips; }
    [Serializable] public class SpawnEntry { public string enemyId; public int count, lane; }
    [Serializable] public class WaveEntry { public SpawnEntry[] spawns; public string closedLane; }
    [Serializable] public class LaneDefinition { public string name; public float length; public Vector2[] points; }
    [Serializable] public class FoundationDefinition { public Vector2 point; public float[] coverage; }
    [Serializable] public class CampaignDefinition { public string[] maps; }
    [Serializable] public class MapDefinition
    {
        public string id, name, shortName, assetId, region, briefing;
        public int startingCaps, lives;
        public float cropTop, cropBottom;
        public WaveEntry[] waves;
        public LaneDefinition[] lanes;
        public FoundationDefinition[] foundations;
    }

    // UnityWebRequest handles Android's jar: StreamingAssets URI as well as file paths.
    public sealed class DataRegistry
    {
        public AssetCatalog Assets { get; private set; }
        public TowerCatalog Towers { get; private set; }
        public EnemyCatalog Enemies { get; private set; }
        public HeroCatalog Heroes { get; private set; }
        public UpgradeCatalog Upgrades { get; private set; }
        public AudioCatalog Audio { get; private set; }
        public MapDefinition[] Maps { get; private set; }
        public MapDefinition Megaton => Maps[0];
        public string Error { get; private set; }

        public IEnumerator Load()
        {
            string[] files = { "AssetManifest.json", "Towers.json", "Enemies.json", "Heroes.json", "Upgrades.json", "AudioCatalog.json", "Campaign.json" };
            string[] texts = new string[files.Length];
            for (int i = 0; i < files.Length; i++)
            {
                int slot = i;
                yield return Read(files[i], text => texts[slot] = text);
                if (Error != null) yield break;
            }

            CampaignDefinition campaign = null;
            try
            {
                Assets = JsonUtility.FromJson<AssetCatalog>(texts[0]);
                Towers = JsonUtility.FromJson<TowerCatalog>(texts[1]);
                Enemies = JsonUtility.FromJson<EnemyCatalog>(texts[2]);
                Heroes = JsonUtility.FromJson<HeroCatalog>(texts[3]);
                Upgrades = JsonUtility.FromJson<UpgradeCatalog>(texts[4]);
                Audio = JsonUtility.FromJson<AudioCatalog>(texts[5]);
                campaign = JsonUtility.FromJson<CampaignDefinition>(texts[6]);
            }
            catch (Exception error) { Error = "Could not parse game data: " + error.Message; }
            if (Error != null) yield break;
            if (campaign?.maps == null || campaign.maps.Length == 0)
            {
                Error = "Campaign has no missions";
                yield break;
            }

            Maps = new MapDefinition[campaign.maps.Length];
            var mapIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < campaign.maps.Length; i++)
            {
                string id = campaign.maps[i];
                if (string.IsNullOrEmpty(id) || !id.StartsWith("map_", StringComparison.Ordinal) ||
                    id.IndexOfAny(new[] { '/', '\\', '.', ':' }) >= 0 || !mapIds.Add(id))
                {
                    Error = "Invalid or duplicate campaign mission ID";
                    yield break;
                }
                string text = null;
                yield return Read("Maps/" + id + ".json", value => text = value);
                if (Error != null) yield break;
                try
                {
                    var map = JsonUtility.FromJson<MapDefinition>(text);
                    Error = map?.id == id ? Validate(Assets, Towers, Enemies, Heroes, Upgrades, Audio, map)
                        : "Campaign mission ID does not match " + id;
                    if (Error == null) Maps[i] = map;
                }
                catch (Exception error) { Error = "Could not parse mission " + id + ": " + error.Message; }
                if (Error != null) yield break;
            }
        }

        private IEnumerator Read(string file, Action<string> accept)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Data", file).Replace('\\', '/');
            if (!path.Contains("://") && !path.StartsWith("jar:")) path = "file://" + path;
            using var request = UnityWebRequest.Get(path);
            var operation = request.SendWebRequest();
            while (!operation.isDone) yield return null;
            if (request.result == UnityWebRequest.Result.Success)
                accept(request.downloadHandler.text);
            else
                Error = file + ": " + (request.error ?? request.result.ToString());
        }

        public static string Validate(AssetCatalog assets, TowerCatalog towers, EnemyCatalog enemies, HeroCatalog heroes, UpgradeCatalog upgrades, AudioCatalog audio, MapDefinition map)
        {
            if (assets?.assets == null || towers?.towers == null || enemies?.enemies == null || heroes?.heroes == null || upgrades?.categories == null || audio?.clips == null || map?.waves == null) return "Missing catalog or map data";
            var ids = new HashSet<string>();
            var categories = new Dictionary<string, string>();
            foreach (var item in assets.assets)
                if (item == null || string.IsNullOrEmpty(item.id) || !ids.Add(item.id) || (item.category != "Towers" && item.category != "Enemies" && item.category != "Heroes" && item.category != "Maps") || !ValidFrameSize(item)) return "Invalid or duplicate asset ID";
                else categories.Add(item.id, item.category);
            var entityIds = new HashSet<string>();
            foreach (var item in towers.towers)
            {
                if (item == null || string.IsNullOrEmpty(item.id) || !entityIds.Add(item.id) || (!ids.Contains(item.assetId) || categories[item.assetId] != "Towers") || (item.damageType != "Ballistic" && item.damageType != "Energy" && item.damageType != "Explosive" && item.damageType != "True") || item.cost <= 0 || item.branches == null || item.branches.Length != 2) return "Invalid tower definition";
                if (!float.IsFinite(item.damage) || item.damage < 0 || !float.IsFinite(item.cooldown) || item.cooldown < 0 ||
                    (item.id != "tower_guard_post" && (item.damage <= 0 || item.cooldown <= 0)) ||
                    !float.IsFinite(item.range) || item.range <= 0 || !float.IsFinite(item.splashRadius) || item.splashRadius < 0 ||
                    !float.IsFinite(item.slowPercent) || item.slowPercent < 0 || item.slowPercent > .9f ||
                    !float.IsFinite(item.slowDuration) || item.slowDuration < 0 || (item.slowPercent > 0 && item.slowDuration <= 0))
                    return "Invalid tower combat values: " + item.id;
                foreach (string branch in item.branches) if (!ids.Contains(branch) || categories[branch] != "Towers") return "Missing tower branch asset: " + branch;
            }
            var enemyIds = new HashSet<string>();
            foreach (var item in enemies.enemies)
                if (item == null || string.IsNullOrEmpty(item.id) || !enemyIds.Add(item.id) || (!ids.Contains(item.assetId) || categories[item.assetId] != "Enemies") ||
                    !float.IsFinite(item.maxHealth) || item.maxHealth <= 0 || !float.IsFinite(item.speed) || item.speed <= 0 ||
                    !float.IsFinite(item.meleeDamage) || item.meleeDamage < 0 || item.bounty < 0 || item.leakDamage <= 0 ||
                    !float.IsFinite(item.ballistic) || item.ballistic < 0 || !float.IsFinite(item.energy) || item.energy < 0 ||
                    !float.IsFinite(item.explosive) || item.explosive < 0) return "Invalid enemy definition";
            foreach (var item in heroes.heroes)
                if (item == null || string.IsNullOrEmpty(item.id) || !entityIds.Add(item.id) || (!ids.Contains(item.assetId) || categories[item.assetId] != "Heroes")) return "Invalid hero definition";
            if (map.lives <= 0 || map.startingCaps < 0 || (!ids.Contains(map.assetId) || categories[map.assetId] != "Maps") || map.waves.Length == 0) return "Invalid map definition";
            var topologyError = ValidateTopology(map);
            if (topologyError != null) return topologyError;
            foreach (var wave in map.waves)
            {
                if (wave?.spawns == null || wave.spawns.Length == 0) return "Invalid wave";
                int closed = string.IsNullOrEmpty(wave.closedLane) ? -1 : Array.FindIndex(map.lanes, lane => lane.name == wave.closedLane);
                if (!string.IsNullOrEmpty(wave.closedLane) && (closed < 0 || map.lanes.Length < 2))
                    return "Unknown or only closed route";
                foreach (var spawn in wave.spawns)
                    if (spawn == null || spawn.count <= 0 || !enemyIds.Contains(spawn.enemyId) ||
                        spawn.lane < 0 || spawn.lane >= map.lanes.Length || spawn.lane == closed)
                        return "Invalid wave enemy or route";
            }
            if (upgrades.categories.Length != 7 || audio.clips.Length == 0) return "Missing upgrade categories or audio clips";
            var upgradeIds = new HashSet<string>();
            foreach (var category in upgrades.categories)
                if (category == null || string.IsNullOrEmpty(category.id) || string.IsNullOrEmpty(category.name) || !upgradeIds.Add(category.id)) return "Invalid upgrade category";
            var audioIds = new HashSet<string>();
            foreach (var clip in audio.clips)
                if (clip == null || string.IsNullOrEmpty(clip.id) || string.IsNullOrEmpty(clip.fallback) || !audioIds.Add(clip.id)) return "Invalid audio clip";
            return null;
        }

        private static bool ValidFrameSize(AssetEntry asset)
        {
            if (asset.category == "Maps" || (asset.category == "Enemies" && asset.cutout))
                return asset.frameSize == 0;
            return !asset.cutout && (asset.frameSize == 256 || asset.frameSize == 512);
        }

        private static string ValidateTopology(MapDefinition map)
        {
            if (string.IsNullOrEmpty(map.name) || string.IsNullOrEmpty(map.region) || string.IsNullOrEmpty(map.briefing) ||
                map.lanes == null || map.lanes.Length == 0 || map.foundations == null || map.foundations.Length == 0 ||
                !InUnit(map.cropTop) || !InUnit(map.cropBottom) || map.cropTop + map.cropBottom >= .5f)
                return "Missing mission layout";
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var lane in map.lanes)
            {
                if (lane == null || string.IsNullOrEmpty(lane.name) || !names.Add(lane.name) ||
                    !float.IsFinite(lane.length) || lane.length <= 0 || lane.points == null || lane.points.Length < 2)
                    return "Invalid or duplicate route";
                foreach (var point in lane.points)
                    if (!ValidPoint(point, map))
                        return "Route point is outside the playable illustration";
            }
            foreach (var pad in map.foundations)
            {
                if (pad == null || !ValidPoint(pad.point, map) || pad.coverage == null || pad.coverage.Length != map.lanes.Length)
                    return "Invalid foundation";
                bool hasCoverage = false;
                for (int i = 0; i < pad.coverage.Length; i++)
                {
                    float center = pad.coverage[i];
                    if (center == -1) continue;
                    if (!float.IsFinite(center) || center < 0 || center > map.lanes[i].length)
                        return "Invalid foundation coverage";
                    hasCoverage = true;
                }
                if (!hasCoverage) return "Foundation does not cover any route";
            }
            return null;
        }

        private static bool ValidPoint(Vector2 point, MapDefinition map) =>
            InUnit(point.x) && InUnit(point.y) && point.y >= map.cropTop && point.y <= 1 - map.cropBottom;

        private static bool InUnit(float value) => value >= 0 && value <= 1;

    }
}
