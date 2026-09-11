using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public sealed class FishingMinigameUI : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(25, 55, 59, 255);
        private static readonly Color Cream = new Color32(255, 245, 215, 255);
        private static readonly Color Gold = new Color32(255, 196, 78, 255);
        private static readonly Color Green = new Color32(114, 224, 118, 255);
        private static readonly Color Red = new Color32(255, 127, 111, 255);
        private const float TrackWidth = 448f;
        private const float ProgressWidth = 368f;

        public bool CancelRequested { get; private set; }
        public event Action<FishingTimingGame.StrikeResult> Struck;

        private FishingTimingGame game;
        private RectTransform safeArea;
        private RectTransform panel;
        private RectTransform lane;
        private RectTransform cursor;
        private RectTransform fill;
        private Image laneFrame;
        private Image progressFill;
        private Image cursorGlow;
        private Image cursorLine;
        private Image hookFace;
        private Button hookButton;
        private TMP_Text hookLabel;
        private TMP_Text cancelLabel;
        private TMP_FontAsset font;
        private Sprite roundedSprite;
        private readonly Image[] zoneImages = new Image[4];
        private float feedbackSeconds;
        private Color feedbackColor;
        private int lastStrikeFrame = -1;
        private Rect previousSafeArea;

        public static FishingMinigameUI Create(Transform parent)
        {
            var root = new GameObject("FishingMinigameUI", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<FishingMinigameUI>();
            view.Build();
            root.SetActive(false);
            return view;
        }

        public void ShowWaiting()
        {
            game = null;
            CancelRequested = false;
            feedbackSeconds = 0f;
            lastStrikeFrame = -1;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ApplyLayout();
            laneFrame.color = Cream;
            hookButton.interactable = false;
            hookLabel.text = Tr("hook");
            cancelLabel.text = Tr("cancel");
            fill.gameObject.SetActive(false);
            cursor.anchoredPosition = Vector2.zero;
            cursorLine.color = Cream;
            cursorGlow.color = Color.clear;
            hookFace.color = new Color32(87, 113, 102, 230);
            foreach (var zone in zoneImages) zone.gameObject.SetActive(false);
        }

        public void BeginCatch(FishingTimingGame timingGame)
        {
            game = timingGame;
            hookButton.interactable = true;
            feedbackSeconds = 0.35f;
            feedbackColor = Gold;
            Draw();
        }

        public void Hide()
        {
            game = null;
            gameObject.SetActive(false);
        }

        private void OnDisable() { CancelRequested = true; }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (Input.GetKeyDown(KeyCode.Escape)) CancelRequested = true;
            if (Screen.safeArea != previousSafeArea) ApplyLayout();
            if (CancelRequested) return;
            if (game == null)
            {
                cursorLine.color = Color.Lerp(Ink, Cream, 0.55f + 0.3f * Mathf.Sin(Time.time * 3f));
                return;
            }

            // Evaluate keyboard presses against the cursor actually shown on screen,
            // just like pointer-down events, before advancing to the next frame.
            if (Input.GetKeyDown(KeyCode.Space)) Strike();
            game.Tick(Time.deltaTime);
            feedbackSeconds = Mathf.Max(0f, feedbackSeconds - Time.deltaTime);
            Draw();
        }

        private void Strike()
        {
            if (game == null || CancelRequested || Time.timeScale <= 0f
                || lastStrikeFrame == Time.frameCount) return;
            lastStrikeFrame = Time.frameCount;
            var result = game.Strike();
            if (result == FishingTimingGame.StrikeResult.Ignored) return;
            bool hit = result == FishingTimingGame.StrikeResult.Hit;
            feedbackSeconds = 0.35f;
            feedbackColor = hit ? Green : Red;
            Struck?.Invoke(result);
            Draw();
        }

        private void Draw()
        {
            cursor.anchoredPosition = new Vector2((game.Cursor - 0.5f) * TrackWidth, 0f);
            bool inGreen = false;
            for (int i = 0; i < zoneImages.Length; i++)
            {
                zoneImages[i].gameObject.SetActive(i < game.ZoneCount);
                if (i >= game.ZoneCount) continue;
                var zone = game.GetZone(i);
                bool used = game.IsZoneUsed(i);
                var rect = zoneImages[i].rectTransform;
                rect.anchoredPosition = new Vector2(((zone.Start + zone.End) * 0.5f - 0.5f) * TrackWidth, 0f);
                rect.sizeDelta = new Vector2((zone.End - zone.Start) * TrackWidth, 38f);
                zoneImages[i].color = used ? new Color32(58, 151, 91, 255) : Green;
                inGreen |= !used && game.Cursor >= zone.Start && game.Cursor <= zone.End;
            }
            fill.gameObject.SetActive(game.Progress > 0f);
            fill.sizeDelta = new Vector2(ProgressWidth * game.Progress, 14f);
            float flash = Mathf.Clamp01(feedbackSeconds / 0.35f);
            laneFrame.color = Color.Lerp(Gold, feedbackColor, flash);
            cursorLine.color = Color.Lerp(Cream, feedbackColor, flash);
            cursorGlow.color = new Color(feedbackColor.r, feedbackColor.g, feedbackColor.b, flash * 0.45f);
            cursor.localScale = Vector3.one * (1f + flash * 0.12f);
            progressFill.color = Color.Lerp(Gold, feedbackColor, flash);
            hookFace.color = inGreen ? new Color32(255, 215, 91, 255) : Gold;
            if (game.IsCaught)
            {
                laneFrame.color = Green;
                progressFill.color = Green;
                hookButton.interactable = false;
            }
        }

        private void Build()
        {
            var root = (RectTransform)transform;
            Stretch(root);
            // Block clicks reaching hidden gameplay controls while the activity is open.
            var blocker = gameObject.AddComponent<Image>();
            blocker.color = Color.clear;
            blocker.raycastTarget = true;
            font = LocalizationManager.Instance != null
                ? LocalizationManager.Instance.GetCurrentTmpFont() : null;
            if (font == null && UIManager.Instance != null)
                font = UIManager.Instance.GetComponentInChildren<TMP_Text>(true)?.font;
            if (font == null) font = TMP_Settings.defaultFontAsset;

            roundedSprite = Resources.Load<Sprite>("FishingRounded");
            safeArea = Rect("SafeArea", root, Vector2.zero, Vector2.zero);
            Stretch(safeArea);
            // A floating group, without a card behind the gameplay view.
            panel = Rect("FishingControls", safeArea, Vector2.zero, new Vector2(480, 184));
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
            panel.pivot = new Vector2(0.5f, 1f);

            var progressTrack = Box("ProgressBorder", panel, new Vector2(0, 78), new Vector2(376, 22), Cream).rectTransform;
            Box("ProgressTrack", progressTrack, Vector2.zero, new Vector2(372, 18), Ink);
            progressFill = Box("CatchFill", progressTrack, new Vector2(-ProgressWidth * 0.5f, 0), new Vector2(ProgressWidth, 14), Gold);
            fill = progressFill.rectTransform;
            fill.pivot = new Vector2(0f, 0.5f);

            Box("LaneShadow", panel, new Vector2(0, 12), new Vector2(480, 58), new Color32(15, 38, 41, 110));
            laneFrame = Box("TimingBorder", panel, new Vector2(0, 16), new Vector2(480, 58), Gold);
            lane = laneFrame.rectTransform;
            Box("Track", lane, Vector2.zero, new Vector2(472, 50), new Color32(20, 57, 60, 240));
            for (int i = 0; i < 4; i++)
                zoneImages[i] = Box("GreenWindow" + i, lane, Vector2.zero, new Vector2(32, 38), Green);
            cursor = Rect("Cursor", lane, Vector2.zero, new Vector2(8, 60));
            cursorGlow = Box("Glow", cursor, Vector2.zero, new Vector2(24, 66), Color.clear);
            cursorLine = Box("Needle", cursor, Vector2.zero, new Vector2(5, 58), Cream);
            Box("TopCap", cursor, new Vector2(0, 30), new Vector2(14, 5), Gold);
            Box("BottomCap", cursor, new Vector2(0, -30), new Vector2(14, 5), Gold);
            AddStrikeTarget(lane.gameObject);

            var cancel = Box("CancelBorder", panel, new Vector2(-135, -56), new Vector2(128, 54), Cream);
            Box("CancelFace", cancel.rectTransform, Vector2.zero, new Vector2(124, 50), new Color32(25, 55, 59, 235));
            cancel.raycastTarget = true;
            var cancelButton = cancel.gameObject.AddComponent<Button>();
            cancelButton.navigation = new Navigation { mode = Navigation.Mode.None };
            cancelButton.onClick.AddListener(() => CancelRequested = true);
            cancelLabel = Text("Label", cancel.rectTransform, Vector2.zero, new Vector2(116, 46), 22, Cream);

            Box("HookShadow", panel, new Vector2(84, -61), new Vector2(244, 62), new Color32(156, 105, 30, 255));
            hookFace = Box("HookButton", panel, new Vector2(84, -56), new Vector2(244, 62), Gold);
            hookFace.raycastTarget = true;
            hookButton = hookFace.gameObject.AddComponent<Button>();
            hookButton.navigation = new Navigation { mode = Navigation.Mode.None };
            hookLabel = Text("Label", hookFace.rectTransform, Vector2.zero, new Vector2(232, 56), 29, Ink);
            AddStrikeTarget(hookFace.gameObject);
            ApplyLayout();
        }

        private void AddStrikeTarget(GameObject target)
        {
            target.GetComponent<Image>().raycastTarget = true;
            var trigger = target.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            entry.callback.AddListener(data =>
            {
                if (data is PointerEventData pointer && pointer.button == PointerEventData.InputButton.Left)
                    Strike();
            });
            trigger.triggers.Add(entry);
        }

        private void OnRectTransformDimensionsChange() { if (panel != null) ApplyLayout(); }

        private void ApplyLayout()
        {
            if (panel == null || Screen.width <= 0 || Screen.height <= 0) return;
            previousSafeArea = Screen.safeArea;
            safeArea.anchorMin = new Vector2(previousSafeArea.xMin / Screen.width, previousSafeArea.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(previousSafeArea.xMax / Screen.width, previousSafeArea.yMax / Screen.height);
            Rect bounds = ((RectTransform)transform).rect;
            float width = bounds.width * previousSafeArea.width / Screen.width;
            float height = bounds.height * previousSafeArea.height / Screen.height;
            float scale = Mathf.Max(0.01f, Mathf.Min(width / 540f, height / 1000f));
            panel.localScale = Vector3.one * scale;
            panel.anchoredPosition = new Vector2(0, -height * 0.12f);
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private Image Box(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = roundedSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2f;
            image.raycastTarget = false;
            return image;
        }

        private TMP_Text Text(string name, Transform parent, Vector2 position, Vector2 size,
            float fontSize, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var text = Rect(name, parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static string Tr(string key) => LocalizationManager.Tr("ui.fishing." + key);
    }
}
