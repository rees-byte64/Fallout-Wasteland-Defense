using UnityEngine;
using WastelandDefense.Data;

namespace WastelandDefense.Core
{
    public static class CampaignProgress
    {
        private const string Prefix = "WastelandDefense.Campaign.BestStars.";

        public static int Stars(MapDefinition map) =>
            Mathf.Clamp(PlayerPrefs.GetInt(Prefix + map.id), 0, 3);

        public static int LatestUnlocked(MapDefinition[] maps)
        {
            int index = 0;
            while (index < maps.Length - 1 && Stars(maps[index]) > 0)
                index++;
            return index;
        }

        public static int RecordClear(MapDefinition map, int lives)
        {
            int stars = lives >= 18 ? 3 : lives >= 12 ? 2 : 1;
            if (stars > Stars(map))
            {
                PlayerPrefs.SetInt(Prefix + map.id, stars);
                PlayerPrefs.Save();
            }
            return stars;
        }
    }
}
