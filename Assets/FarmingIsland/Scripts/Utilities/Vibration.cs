using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public static class Vibration
    {
        public static void Vibrate()
        {
            if (!SaveManager.Settings.VibrationEnabled) return;

#if UNITY_ANDROID || UNITY_IOS
            if (Application.isMobilePlatform)
                Handheld.Vibrate();
#endif
        }
    }
}
