using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using WastelandDefense.Data;
using WastelandDefense.UI;

namespace WastelandDefense.Core
{
    public static class GameServices
    {
        public static DataRegistry Registry;
        public static int MissionIndex;
    }
    public sealed class Boot : MonoBehaviour
    {
        private IEnumerator Start()
        {
            if (Application.isMobilePlatform)
            {
                Screen.orientation = ScreenOrientation.Portrait;
                Application.targetFrameRate = 60;
            }
            var canvas = FieldUi.CreateCanvas("Boot Canvas");
            FieldUi.Image(canvas, "Loading background", FieldUi.Coal);
            var cover = Resources.Load<Texture2D>("Art/Portrait/deployment");
            if (cover != null)
                PrototypeScreen.AddCover(canvas, cover);
            var safe = FieldUi.SafeFrame(canvas);
            PrototypeScreen.CreateTitle(safe);
            var loading = PrototypeScreen.ShowLoadStatus(safe, "LOADING…");
            GameServices.Registry = null;
            var registry = new DataRegistry();
            yield return registry.Load();
            if (registry.Error != null)
            {
                Debug.LogError("Data validation failed: " + registry.Error);
                Destroy(loading.transform.parent.gameObject);
                PrototypeScreen.ShowLoadStatus(safe, "COULD NOT LOAD GAME DATA", true);
                yield break;
            }
            GameServices.Registry = registry;
            GameServices.MissionIndex = CampaignProgress.LatestUnlocked(registry.Maps);
            SceneManager.LoadScene("WorldMap");
        }
    }
}
