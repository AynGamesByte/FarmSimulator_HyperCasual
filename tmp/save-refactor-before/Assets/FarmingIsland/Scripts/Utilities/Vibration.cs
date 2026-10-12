using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public static class Vibration
    {
        public static void Vibrate()
        {
            if (PlayerPrefs.GetInt("Vibration ON", 1) <= 0) return;

#if UNITY_ANDROID || UNITY_IOS
            if (Application.isMobilePlatform)
                Handheld.Vibrate();
#endif
        }
    }
}
