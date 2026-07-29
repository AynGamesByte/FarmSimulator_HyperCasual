using DG.Tweening;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [CreateAssetMenu(
        fileName = "DefaultGameFeelProfile",
        menuName = "FarmingIsland/Game Feel Profile")]
    public class GameFeelProfile : ScriptableObject
    {
        [Header("World item popup")]
        [SerializeField] private Vector2 popupSize = new Vector2(164f, 64f);
        [SerializeField, Min(16f)] private float popupIconSize = 50f;
        [SerializeField, Min(8f)] private float popupFontSize = 32f;
        [SerializeField, Min(0.1f)] private float popupBaseScale = 1.12f;
        [SerializeField, Min(0.01f)] private float popupStartScale = 0.52f;
        [SerializeField, Min(0.1f)] private float popupPeakScale = 1.22f;
        [SerializeField, Min(0f)] private float popupMoveUpPixels = 92f;
        [SerializeField, Min(0f)] private float popupHorizontalJitter = 18f;
        [SerializeField, Min(0.1f)] private float popupDuration = 0.9f;
        [SerializeField, Range(0f, 1f)] private float popupFadeStart = 0.58f;
        [SerializeField, Min(0f)] private float popupMergeWindow = 0.2f;
        [SerializeField, Min(0f)] private float popupMergeDistancePixels = 110f;
        [SerializeField, Min(1)] private int maxWorldPopups = 10;
        [SerializeField] private Ease popupMoveEase = Ease.OutCubic;
        [SerializeField] private Color popupTextColor = Color.white;

        [Header("HUD icon flight")]
        [SerializeField, Min(24f)] private float flyIconSize = 70f;
        [SerializeField, Min(1)] private int maxFlyIcons = 3;
        [SerializeField, Min(0f)] private float flyScatterRadius = 62f;
        [SerializeField, Min(0.01f)] private float flyScatterSeconds = 0.17f;
        [SerializeField, Min(0f)] private float flyHoldSeconds = 0.04f;
        [SerializeField, Min(0.01f)] private float flySeconds = 0.5f;
        [SerializeField, Min(0f)] private float flyStaggerSeconds = 0.055f;
        [SerializeField, Min(0.01f)] private float flyStartScale = 0.48f;
        [SerializeField, Min(0.01f)] private float flyPeakScale = 1.06f;
        [SerializeField, Min(0.01f)] private float flyTargetScale = 0.2f;
        [SerializeField, Min(0f)] private float flyArcHeight = 58f;
        [SerializeField, Min(0f)] private float flyFadeSeconds = 0.09f;
        [SerializeField] private Ease flyEase = Ease.InCubic;

        [Header("Target reaction")]
        [SerializeField, Min(0f)] private float targetPunchScale = 0.14f;
        [SerializeField, Min(0f)] private float targetPunchSeconds = 0.22f;
        [SerializeField, Range(1, 20)] private int targetPunchVibrato = 6;
        [SerializeField, Range(0f, 1f)] private float targetPunchElasticity = 0.55f;

        public Vector2 PopupSize => popupSize;
        public float PopupIconSize => popupIconSize;
        public float PopupFontSize => popupFontSize;
        public float PopupBaseScale => popupBaseScale;
        public float PopupStartScale => popupStartScale;
        public float PopupPeakScale => popupPeakScale;
        public float PopupMoveUpPixels => popupMoveUpPixels;
        public float PopupHorizontalJitter => popupHorizontalJitter;
        public float PopupDuration => popupDuration;
        public float PopupFadeStart => popupFadeStart;
        public float PopupMergeWindow => popupMergeWindow;
        public float PopupMergeDistancePixels => popupMergeDistancePixels;
        public int MaxWorldPopups => Mathf.Max(1, maxWorldPopups);
        public Ease PopupMoveEase => popupMoveEase;
        public Color PopupTextColor => popupTextColor;

        public float FlyIconSize => flyIconSize;
        public int MaxFlyIcons => Mathf.Max(1, maxFlyIcons);
        public float FlyScatterRadius => flyScatterRadius;
        public float FlyScatterSeconds => flyScatterSeconds;
        public float FlyHoldSeconds => flyHoldSeconds;
        public float FlySeconds => flySeconds;
        public float FlyStaggerSeconds => flyStaggerSeconds;
        public float FlyStartScale => flyStartScale;
        public float FlyPeakScale => flyPeakScale;
        public float FlyTargetScale => flyTargetScale;
        public float FlyArcHeight => flyArcHeight;
        public float FlyFadeSeconds => Mathf.Min(flyFadeSeconds, flySeconds);
        public Ease FlyEase => flyEase;

        public float TargetPunchScale => targetPunchScale;
        public float TargetPunchSeconds => targetPunchSeconds;
        public int TargetPunchVibrato => targetPunchVibrato;
        public float TargetPunchElasticity => targetPunchElasticity;

        public int GetFlyIconCount(int amount)
        {
            if (amount <= 1)
                return 1;

            if (amount <= 5)
                return Mathf.Min(2, MaxFlyIcons);

            return MaxFlyIcons;
        }

        public static GameFeelProfile CreateRuntimeDefault()
        {
            GameFeelProfile profile = CreateInstance<GameFeelProfile>();
            profile.name = "RuntimeGameFeelProfile";
            return profile;
        }
    }
}
