using System;
using System.Collections.Generic;
using UnityEngine;
using WastelandDefense.Data;

namespace WastelandDefense.UI
{
    internal sealed class FieldArt : IDisposable
    {
        private const string Root = "Art/Portrait/";
        public static readonly string[] TowerIds =
        {
            "tower_guard_post", "tower_ballistic", "tower_energy", "tower_explosive", "tower_cryo_chem"
        };
        public readonly Texture2D Board;
        public readonly Texture2D Deployment;
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        [Serializable] private sealed class Atlas { public Tile[] sprites; }
        [Serializable] private sealed class Tile { public string id; public int x, y, width, height; }

        public static Texture2D LoadDeployment() => Load<Texture2D>("deployment");

        public static Texture2D LoadMissionPreview(MapDefinition map) =>
            map.id == "map_01_megaton" ? LoadDeployment() : Load<Texture2D>(map.assetId);

        public FieldArt(DataRegistry registry, MapDefinition map)
        {
            Board = Load<Texture2D>(map.assetId);
            Deployment = LoadMissionPreview(map);
            try
            {
                AddAtlas("atlas", "sprites");
                if (map != registry.Megaton)
                    AddAtlas("campaign_atlas", "campaign_sprites");
                Get("build_pad");
                Get("sentry");
                foreach (var id in TowerIds)
                {
                    var tower = Array.Find(registry.Towers.towers, entry => entry.id == id);
                    if (tower == null)
                        throw new InvalidOperationException("Missing playable tower definition " + id);
                    Tower(tower.assetId, 1);
                    Tower(tower.assetId, 2);
                }
                foreach (var wave in map.waves)
                    foreach (var spawn in wave.spawns)
                        Get(Array.Find(registry.Enemies.enemies, enemy => enemy.id == spawn.enemyId).assetId);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private void AddAtlas(string definition, string texture)
        {
            var sheet = Load<Texture2D>(texture);
            var atlas = JsonUtility.FromJson<Atlas>(Load<TextAsset>(definition).text);
            if (atlas?.sprites == null)
                throw new InvalidOperationException("Portrait atlas contains no sprites.");
            foreach (var tile in atlas.sprites)
            {
                if (tile == null || string.IsNullOrEmpty(tile.id) ||
                    tile.width <= 0 || tile.height <= 0 || tile.x < 0 || tile.y < 0 ||
                    tile.x + tile.width > sheet.width || tile.y + tile.height > sheet.height ||
                    sprites.ContainsKey(tile.id))
                    throw new InvalidOperationException("Invalid portrait sprite " + tile?.id);
                var rect = new Rect(tile.x, sheet.height - tile.y - tile.height, tile.width, tile.height);
                sprites.Add(tile.id, Sprite.Create(sheet, rect, new Vector2(.5f, .04f), 100, 0, SpriteMeshType.FullRect));
            }
        }

        public Sprite Tower(string assetId, int tier)
        {
            // These two catalog defenses predate the portrait art atlas. Reuse the
            // closest existing portrait proxy until their dedicated art is imported.
            string portraitId = assetId switch
            {
                "tower_explosive" => "tower_ballistic",
                "tower_cryo_chem" => "tower_energy",
                _ => assetId
            };
            return Get(tier == 2 ? portraitId + "_t2" : portraitId);
        }

        public Sprite Get(string id)
        {
            if (!sprites.TryGetValue(id, out var sprite))
                throw new InvalidOperationException("Missing portrait sprite " + id);
            return sprite;
        }

        private static T Load<T>(string name) where T : UnityEngine.Object
        {
            var asset = Resources.Load<T>(Root + name);
            if (asset == null)
                throw new InvalidOperationException("Missing portrait asset " + name);
            return asset;
        }

        public void Dispose()
        {
            foreach (var sprite in sprites.Values)
                UnityEngine.Object.Destroy(sprite);
            sprites.Clear();
        }
    }

    internal sealed class MissionBoard
    {
        public readonly MapDefinition Map;
        public readonly Rect Crop;
        public readonly Vector2[] Pads;

        public MissionBoard(MapDefinition map)
        {
            Map = map;
            Crop = new Rect(0, map.cropBottom, 1, 1 - map.cropTop - map.cropBottom);
            Pads = Array.ConvertAll(map.foundations, pad => OnBoard(pad.point));
        }

        // Data points follow the illustrated road, with Y measured from the top edge.
        public Vector2 OnLane(int route, float progress)
        {
            var lane = Map.lanes[route];
            var points = lane.points;
            float sample = Mathf.Clamp01(progress / lane.length) * (points.Length - 1);
            int i = Mathf.Min((int)sample, points.Length - 2);
            float t = sample - i;
            var a = points[Mathf.Max(0, i - 1)];
            var b = points[i];
            var c = points[i + 1];
            var d = points[Mathf.Min(points.Length - 1, i + 2)];
            var point = .5f * (2 * b + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t +
                (-a + 3 * b - 3 * c + d) * t * t * t);
            return OnBoard(point);
        }

        private Vector2 OnBoard(Vector2 point) => new Vector2(point.x, (1 - point.y - Crop.y) / Crop.height);
    }
}
