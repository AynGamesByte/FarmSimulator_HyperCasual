using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public sealed class MobileJoystickArea : MonoBehaviour, ICanvasRaycastFilter
    {
        public bool IsRaycastLocationValid(Vector2 point, Camera eventCamera)
        {
            return !GameplayInput.UsesMobileControls
                || (point.x < Screen.width * 0.5f && MobileControlsUI.Instance != null
                    && MobileControlsUI.Instance.CanUseControls);
        }
    }
}
