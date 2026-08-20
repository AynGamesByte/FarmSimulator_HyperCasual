using System;
using System.Linq;
using UnityEngine;

namespace CryingSnow.FarmingIsland.DebugTools
{
    public sealed class CuteCharacterAnimationPreview : MonoBehaviour
    {
        [SerializeField] private Animator animator;

        private AnimationClip[] clips = Array.Empty<AnimationClip>();
        private int currentIndex;
        private bool paused;
        private float playbackSpeed = 1f;
        private Vector2 scrollPosition;
        private Vector3 animatorStartLocalPosition;
        private Quaternion animatorStartLocalRotation;
        private GUIStyle titleStyle;
        private GUIStyle currentStyle;
        private GUIStyle buttonStyle;
        private GUIStyle selectedButtonStyle;
        private GUIStyle hintStyle;

        public void Configure(Animator targetAnimator)
        {
            animator = targetAnimator;
        }

        private void Awake()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                Debug.LogError("Animation preview requires an Animator with a controller.", this);
                enabled = false;
                return;
            }

            clips = animator.runtimeAnimatorController.animationClips
                .Where(clip => clip != null)
                .GroupBy(clip => clip.name, StringComparer.Ordinal)
                .Select(group => group.First())
                .OrderBy(clip => clip.name, StringComparer.Ordinal)
                .ToArray();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animatorStartLocalPosition = animator.transform.localPosition;
            animatorStartLocalRotation = animator.transform.localRotation;

            int idleIndex = Array.FindIndex(
                clips,
                clip => clip.name.IndexOf("Idle_Relaxed", StringComparison.OrdinalIgnoreCase) >= 0);
            currentIndex = idleIndex >= 0 ? idleIndex : 0;
            PlayCurrent();
        }

        private void Update()
        {
            if (animator != null)
                animator.speed = paused ? 0f : playbackSpeed;
        }

        private void OnGUI()
        {
            if (clips.Length == 0 || animator == null)
                return;

            EnsureStyles();
            HandleKeyboard(Event.current);

            float panelHeight = Mathf.Max(420f, Screen.height - 32f);
            GUILayout.BeginArea(new Rect(16f, 16f, 440f, panelHeight), GUI.skin.box);
            GUILayout.Label("CUTE CHARACTER — ANIMATION TEST", titleStyle);
            GUILayout.Space(4f);
            GUILayout.Label($"{currentIndex + 1} / {clips.Length}", hintStyle);
            GUILayout.Label(GetReadableName(clips[currentIndex].name), currentStyle);
            GUILayout.Label(
                $"Длительность: {clips[currentIndex].length:0.00} сек.   Скорость: {playbackSpeed:0.00}x",
                hintStyle);

            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("◀ НАЗАД", buttonStyle, GUILayout.Height(38f)))
                Previous();
            if (GUILayout.Button(paused ? "▶ ПРОДОЛЖИТЬ" : "Ⅱ ПАУЗА", buttonStyle, GUILayout.Height(38f)))
                paused = !paused;
            if (GUILayout.Button("ПОВТОР", buttonStyle, GUILayout.Height(38f)))
                PlayCurrent();
            if (GUILayout.Button("ВПЕРЁД ▶", buttonStyle, GUILayout.Height(38f)))
                Next();
            GUILayout.EndHorizontal();

            GUILayout.Space(7f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("0.25x", hintStyle, GUILayout.Width(45f));
            playbackSpeed = GUILayout.HorizontalSlider(playbackSpeed, 0.25f, 2f);
            GUILayout.Label("2x", hintStyle, GUILayout.Width(25f));
            GUILayout.EndHorizontal();

            GUILayout.Space(8f);
            GUILayout.Label("ВСЕ АНИМАЦИИ", titleStyle);
            scrollPosition = GUILayout.BeginScrollView(
                scrollPosition,
                GUILayout.Height(Mathf.Max(190f, panelHeight - 245f)));
            for (int index = 0; index < clips.Length; index++)
            {
                GUIStyle style = index == currentIndex ? selectedButtonStyle : buttonStyle;
                if (GUILayout.Button(GetReadableName(clips[index].name), style, GUILayout.Height(31f)))
                {
                    currentIndex = index;
                    PlayCurrent();
                }
            }
            GUILayout.EndScrollView();

            GUILayout.Space(5f);
            GUILayout.Label("←/→ — переключить   Space — пауза   R — повтор", hintStyle);
            GUILayout.EndArea();
        }

        private void HandleKeyboard(Event guiEvent)
        {
            if (guiEvent == null || guiEvent.type != EventType.KeyDown)
                return;

            switch (guiEvent.keyCode)
            {
                case KeyCode.LeftArrow:
                    Previous();
                    guiEvent.Use();
                    break;
                case KeyCode.RightArrow:
                    Next();
                    guiEvent.Use();
                    break;
                case KeyCode.Space:
                    paused = !paused;
                    guiEvent.Use();
                    break;
                case KeyCode.R:
                    PlayCurrent();
                    guiEvent.Use();
                    break;
            }
        }

        private void Previous()
        {
            currentIndex = (currentIndex - 1 + clips.Length) % clips.Length;
            PlayCurrent();
        }

        private void Next()
        {
            currentIndex = (currentIndex + 1) % clips.Length;
            PlayCurrent();
        }

        private void PlayCurrent()
        {
            if (animator == null || clips.Length == 0)
                return;

            paused = false;
            animator.speed = playbackSpeed;
            animator.applyRootMotion = false;
            animator.transform.localPosition = animatorStartLocalPosition;
            animator.transform.localRotation = animatorStartLocalRotation;
            animator.Rebind();
            animator.Play(clips[currentIndex].name, 0, 0f);
            animator.Update(0f);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null)
                return;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            currentStyle = new GUIStyle(titleStyle)
            {
                fontSize = 21,
                normal = { textColor = new Color(1f, 0.67f, 0.16f) }
            };
            hintStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                normal = { textColor = new Color(0.82f, 0.84f, 0.9f) }
            };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };
            selectedButtonStyle = new GUIStyle(buttonStyle)
            {
                normal =
                {
                    textColor = Color.black,
                    background = MakeTexture(new Color(1f, 0.58f, 0.08f))
                }
            };
        }

        private static Texture2D MakeTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private static string GetReadableName(string clipName)
        {
            return clipName
                .Replace("Skeleton_01_", string.Empty)
                .Replace("_001", string.Empty)
                .Replace('_', ' ')
                .Trim();
        }
    }
}
