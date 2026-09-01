using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CryingSnow.FarmingIsland.DebugTools
{
    public sealed class KayKitAnimationPreview : MonoBehaviour
    {
        [SerializeField] private Animator animator;

        private AnimationClip[] clips = Array.Empty<AnimationClip>();
        private AnimationClip[] filteredClips = Array.Empty<AnimationClip>();
        private int currentIndex;
        private bool paused;
        private float playbackSpeed = 1f;
        private string searchText = string.Empty;
        private string appliedSearchText = string.Empty;
        private Vector2 scrollPosition;
        private Vector3 animatorStartLocalPosition;
        private Quaternion animatorStartLocalRotation;
        private GUIStyle titleStyle;
        private GUIStyle currentStyle;
        private GUIStyle buttonStyle;
        private GUIStyle selectedButtonStyle;
        private GUIStyle hintStyle;
        private Texture2D selectedBackground;

        public void Configure(Animator targetAnimator)
        {
            animator = targetAnimator;
        }

        private void Awake()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>(true);

            if (animator == null || animator.runtimeAnimatorController == null)
            {
                Debug.LogError(
                    "KayKit animation preview requires an Animator with a controller.",
                    this);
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

            ApplyFilter(forceSelection: true);
            int idleIndex = Array.FindIndex(
                filteredClips,
                clip => string.Equals(
                    clip.name,
                    "Idle_A",
                    StringComparison.OrdinalIgnoreCase));
            currentIndex = idleIndex >= 0 ? idleIndex : 0;
            PlayCurrent();
        }

        private void Update()
        {
            if (animator == null)
                return;

            animator.speed = paused ? 0f : playbackSpeed;
            if (paused || filteredClips.Length == 0 || animator.IsInTransition(0))
                return;

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.normalizedTime >= 1f)
                PlayCurrent();
        }

        private void OnGUI()
        {
            if (clips.Length == 0 || animator == null)
                return;

            EnsureStyles();
            HandleKeyboard(Event.current);

            float panelHeight = Mathf.Max(470f, Screen.height - 32f);
            GUILayout.BeginArea(
                new Rect(16f, 16f, 470f, panelHeight),
                GUI.skin.box);
            GUILayout.Label("KAYKIT ANIMATION TEST", titleStyle);
            GUILayout.Space(3f);

            AnimationClip current = GetCurrentClip();
            string counter = filteredClips.Length > 0
                ? $"{currentIndex + 1} / {filteredClips.Length}"
                : "0 / 0";
            GUILayout.Label(counter, hintStyle);
            GUILayout.Label(
                current != null ? GetReadableName(current.name) : "No matches",
                currentStyle);
            if (current != null)
            {
                GUILayout.Label(
                    $"Length: {current.length:0.00}s   Speed: {playbackSpeed:0.00}x",
                    hintStyle);
            }

            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("PREVIOUS", buttonStyle, GUILayout.Height(38f)))
                Previous();
            if (GUILayout.Button(
                    paused ? "RESUME" : "PAUSE",
                    buttonStyle,
                    GUILayout.Height(38f)))
            {
                paused = !paused;
            }
            if (GUILayout.Button("REPLAY", buttonStyle, GUILayout.Height(38f)))
                PlayCurrent();
            if (GUILayout.Button("NEXT", buttonStyle, GUILayout.Height(38f)))
                Next();
            GUILayout.EndHorizontal();

            GUILayout.Space(7f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("0.25x", hintStyle, GUILayout.Width(45f));
            playbackSpeed = GUILayout.HorizontalSlider(
                playbackSpeed,
                0.25f,
                2f);
            GUILayout.Label("2x", hintStyle, GUILayout.Width(25f));
            GUILayout.EndHorizontal();

            GUILayout.Space(8f);
            GUILayout.Label("SEARCH", titleStyle);
            searchText = GUILayout.TextField(searchText ?? string.Empty);
            if (!string.Equals(
                    searchText,
                    appliedSearchText,
                    StringComparison.Ordinal))
            {
                ApplyFilter(forceSelection: true);
            }

            GUILayout.Space(6f);
            GUILayout.Label(
                $"ANIMATIONS ({filteredClips.Length} / {clips.Length})",
                titleStyle);
            scrollPosition = GUILayout.BeginScrollView(
                scrollPosition,
                GUILayout.Height(Mathf.Max(180f, panelHeight - 315f)));
            for (int index = 0; index < filteredClips.Length; index++)
            {
                GUIStyle style = index == currentIndex
                    ? selectedButtonStyle
                    : buttonStyle;
                if (GUILayout.Button(
                        GetReadableName(filteredClips[index].name),
                        style,
                        GUILayout.Height(31f)))
                {
                    currentIndex = index;
                    PlayCurrent();
                }
            }
            GUILayout.EndScrollView();

            GUILayout.Space(5f);
            GUILayout.Label(
                "Left/Right: switch   Space: pause   R: replay   Esc: clear search",
                hintStyle);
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
                case KeyCode.Escape:
                    searchText = string.Empty;
                    ApplyFilter(forceSelection: true);
                    guiEvent.Use();
                    break;
            }
        }

        private void ApplyFilter(bool forceSelection)
        {
            appliedSearchText = searchText ?? string.Empty;
            string query = appliedSearchText.Trim();
            AnimationClip previous = GetCurrentClip();

            filteredClips = string.IsNullOrEmpty(query)
                ? clips
                : clips.Where(
                        clip => clip.name.IndexOf(
                            query,
                            StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToArray();

            if (filteredClips.Length == 0)
            {
                currentIndex = 0;
                return;
            }

            int previousIndex = previous != null
                ? Array.IndexOf(filteredClips, previous)
                : -1;
            currentIndex = previousIndex >= 0
                ? previousIndex
                : Mathf.Clamp(currentIndex, 0, filteredClips.Length - 1);

            if (forceSelection)
                PlayCurrent();
        }

        private AnimationClip GetCurrentClip()
        {
            if (filteredClips == null || filteredClips.Length == 0)
                return null;

            currentIndex = Mathf.Clamp(
                currentIndex,
                0,
                filteredClips.Length - 1);
            return filteredClips[currentIndex];
        }

        private void Previous()
        {
            if (filteredClips.Length == 0)
                return;

            currentIndex =
                (currentIndex - 1 + filteredClips.Length)
                % filteredClips.Length;
            PlayCurrent();
        }

        private void Next()
        {
            if (filteredClips.Length == 0)
                return;

            currentIndex = (currentIndex + 1) % filteredClips.Length;
            PlayCurrent();
        }

        private void PlayCurrent()
        {
            AnimationClip clip = GetCurrentClip();
            if (animator == null || clip == null)
                return;

            paused = false;
            animator.speed = playbackSpeed;
            animator.applyRootMotion = false;
            animator.transform.localPosition = animatorStartLocalPosition;
            animator.transform.localRotation = animatorStartLocalRotation;
            animator.Rebind();
            animator.Play(clip.name, 0, 0f);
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
            selectedBackground = MakeTexture(
                new Color(1f, 0.58f, 0.08f));
            selectedButtonStyle = new GUIStyle(buttonStyle);
            selectedButtonStyle.normal.textColor = Color.black;
            selectedButtonStyle.normal.background = selectedBackground;
        }

        private static Texture2D MakeTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private static string GetReadableName(string clipName)
        {
            return string.IsNullOrWhiteSpace(clipName)
                ? "Animation"
                : clipName.Replace('_', ' ').Trim();
        }

        private void OnDestroy()
        {
            if (selectedBackground != null)
                Destroy(selectedBackground);
        }
    }
}
