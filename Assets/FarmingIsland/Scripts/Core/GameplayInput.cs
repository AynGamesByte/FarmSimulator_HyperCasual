using GamePush;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    // Mobile only changes the source of commands. Desktop keeps Unity's original input.
    internal static class GameplayInput
    {
        private static bool deviceResolved;
        private static bool mobile;

        public static bool UsesMobileControls
        {
            get
            {
#if UNITY_EDITOR
                // Load the emulator settings explicitly. GP_Settings otherwise defaults to mobile
                // until its editor singleton has been opened, and a cached result stays stale.
                GP_Settings emulator = Plugins.GamePush.Editor.GP_SettingsWrap.instance.settings;
                return emulator != null && emulator.platformSettings != null
                    && emulator.platformSettings.IsMobile;
#else
#if UNITY_WEBGL
                if (!deviceResolved && GP_Init.isReady)
                {
                    mobile = GP_Device.IsMobile();
                    deviceResolved = true;
                }
                if (deviceResolved) return mobile;
#endif
                return Application.isMobilePlatform
                    || SystemInfo.deviceType == DeviceType.Handheld;
#endif
            }
        }

        public static bool ActionHeld => UsesMobileControls
            ? MobileControlsUI.Instance != null && MobileControlsUI.Instance.ActionHeld
            : Input.GetMouseButton(0);
        public static bool ActionDown => UsesMobileControls
            ? MobileControlsUI.Instance != null && MobileControlsUI.Instance.ActionDown
            : Input.GetMouseButtonDown(0);
        public static bool ActionUp => UsesMobileControls
            ? MobileControlsUI.Instance != null && MobileControlsUI.Instance.ActionUp
            : Input.GetMouseButtonUp(0);
        public static bool JumpDown => UsesMobileControls
            ? MobileControlsUI.Instance != null && MobileControlsUI.Instance.JumpDown
            : SimpleInput.GetButtonDown("Jump");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            deviceResolved = false;
            mobile = false;
        }
    }
}
