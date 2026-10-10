using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;
using DG.Tweening;

namespace CryingSnow.FarmingIsland
{
    public class AudioManager : MonoBehaviour
    {
        private const string SfxEnabledPrefsKey = "SFX ON";
        private const string BgmEnabledPrefsKey = "BGM ON";
        private const string SfxVolumePrefsKey = "SFX Volume Value";
        private const string BgmVolumePrefsKey = "BGM Volume Value";
        private const float DefaultSfxVolume = 0.8f;
        private const float DefaultBgmVolume = 0.6f;

        public static AudioManager Instance { get; private set; }

        [Header("Audio Mixer")]
        [SerializeField, Tooltip("Audio mixer to control the game's audio groups.")]
        private AudioMixer audioMixer;

        [SerializeField, Tooltip("Audio mixer group used for all background music (BGM).")]
        private AudioMixerGroup _BGMMixerGroup;

        [SerializeField, Tooltip("Audio mixer group used for all sound effects (SFX).")]
        private AudioMixerGroup _SFXMixerGroup;

        [Header("BGM Settings")]
        [SerializeField, Tooltip("Default volume level for background music audio source.")]
        private float defaultBGMVolume = 0.5f;

        [SerializeField, Tooltip("Duration (in seconds) used for fading BGM in and out.")]
        private float fadeDuration = 0.75f;

        [SerializeField, Tooltip("Background tracks played in order. Add or remove clips here to change the playlist.")]
        private List<AudioClip> bgmPlaylist = new List<AudioClip>();

        [Header("SFX Settings")]
        [SerializeField, Tooltip("Minimum time between playing sound effects.")]
        private float minPlayRate = 0.05f;

        [SerializeField, Range(0f, 1f), Tooltip("Volume multiplier used for axe and pickaxe hit variations.")]
        private float toolHitVolumeScale = 0.2f;

        [SerializeField, Min(0.01f), Tooltip("Distance in world units at which spatial looping SFX start fading. Applies to newly created sources.")]
        private float loopSfxMinDistance = 2f;

        [SerializeField, Min(0.01f), Tooltip("Distance in world units at which spatial looping SFX become silent. Applies to newly created sources.")]
        private float loopSfxMaxDistance = 14f;

        [SerializeField, Tooltip("List of audio data for sound effects.")]
        private List<AudioData> SFXList;

        public bool IsSFXOn { get; private set; }
        public bool IsBGMOn { get; private set; }
        public float SFXVolume { get; private set; }
        public float BGMVolume { get; private set; }

        private AudioSource _BGMPlayer;
        private AudioSource _SFXPlayer;

        private Dictionary<AudioID, AudioData> _SFXLookup;
        private readonly Dictionary<SFXVariantGroup, int> _lastVariantIndices =
            new Dictionary<SFXVariantGroup, int>();
        private AudioClip currentBGM;
        private Coroutine bgmPlaylistRoutine;
        private bool bgmPausedForSFX;
        private float originalBGMVolume;
        private float cooldown;
        private bool platformAllMuted;
        private bool platformSfxMuted;
        private bool platformMusicMuted;
        private GamePushService platformSoundSource;

        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            InitializeAudioSources();
            InitializeAudioSettings();

            originalBGMVolume = _BGMPlayer.volume;
            _SFXLookup = SFXList
                .Where(x => x != null && x.clip != null)
                .GroupBy(x => x.id)
                .ToDictionary(x => x.Key, x => x.First());
        }

        private void OnEnable()
        {
            if (Instance != this)
                return;

            BindPlatformSoundState();
        }

        private void OnDisable()
        {
            if (platformSoundSource != null)
            {
                platformSoundSource.PlatformSoundStateChanged -=
                    HandlePlatformSoundStateChanged;
                platformSoundSource = null;
            }
        }

        private void Start()
        {
            // AudioMixer exposed parameters are not guaranteed to accept
            // SetFloat during Awake. Reapply saved/effective values once the
            // audio system is fully initialized.
            ApplyEffectiveSFXVolume();
            ApplyEffectiveBGMVolume();
        }

        void Update()
        {
            if (cooldown > 0) cooldown -= Time.deltaTime;
        }

        private void InitializeAudioSources()
        {
            _BGMPlayer = gameObject.AddComponent<AudioSource>();
            _BGMPlayer.outputAudioMixerGroup = _BGMMixerGroup;
            _BGMPlayer.playOnAwake = false;
            _BGMPlayer.volume = defaultBGMVolume;

            _SFXPlayer = gameObject.AddComponent<AudioSource>();
            _SFXPlayer.outputAudioMixerGroup = _SFXMixerGroup;
            _SFXPlayer.playOnAwake = false;
        }

        private void InitializeAudioSettings()
        {
            IsSFXOn = PlayerPrefs.GetInt(SfxEnabledPrefsKey, 1) > 0;
            IsBGMOn = PlayerPrefs.GetInt(BgmEnabledPrefsKey, 1) > 0;

            float savedSfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(
                SfxVolumePrefsKey,
                DefaultSfxVolume));
            float savedBgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(
                BgmVolumePrefsKey,
                DefaultBgmVolume));

            SFXVolume = IsSFXOn ? savedSfxVolume : 0f;
            BGMVolume = IsBGMOn ? savedBgmVolume : 0f;
            ApplyEffectiveSFXVolume();
            ApplyEffectiveBGMVolume();
        }

        public void SetSFX(bool isOn)
        {
            if (isOn)
            {
                float savedVolume = PlayerPrefs.GetFloat(
                    SfxVolumePrefsKey,
                    DefaultSfxVolume);
                SetSFXVolume(savedVolume > 0.0001f
                    ? savedVolume
                    : DefaultSfxVolume);
                return;
            }

            IsSFXOn = false;
            SFXVolume = 0f;
            ApplyEffectiveSFXVolume();
            PlayerPrefs.SetInt(SfxEnabledPrefsKey, 0);
        }

        public void SetBGM(bool isOn)
        {
            if (isOn)
            {
                float savedVolume = PlayerPrefs.GetFloat(
                    BgmVolumePrefsKey,
                    DefaultBgmVolume);
                SetBGMVolume(savedVolume > 0.0001f
                    ? savedVolume
                    : DefaultBgmVolume);
                return;
            }

            IsBGMOn = false;
            BGMVolume = 0f;
            ApplyEffectiveBGMVolume();
            PlayerPrefs.SetInt(BgmEnabledPrefsKey, 0);
        }

        public void SetSFXVolume(float volume)
        {
            SFXVolume = Mathf.Clamp01(volume);
            IsSFXOn = SFXVolume > 0.0001f;

            ApplyEffectiveSFXVolume();
            PlayerPrefs.SetFloat(SfxVolumePrefsKey, SFXVolume);
            PlayerPrefs.SetInt(SfxEnabledPrefsKey, IsSFXOn ? 1 : 0);
        }

        public void SetBGMVolume(float volume)
        {
            BGMVolume = Mathf.Clamp01(volume);
            IsBGMOn = BGMVolume > 0.0001f;

            ApplyEffectiveBGMVolume();
            PlayerPrefs.SetFloat(BgmVolumePrefsKey, BGMVolume);
            PlayerPrefs.SetInt(BgmEnabledPrefsKey, IsBGMOn ? 1 : 0);
        }

        /// <summary>
        /// Applies temporary platform mute state without changing the player's
        /// saved volume or enabled preferences.
        /// </summary>
        public void SetPlatformSoundState(
            bool allMuted,
            bool sfxMuted,
            bool musicMuted)
        {
            if (platformAllMuted == allMuted
                && platformSfxMuted == sfxMuted
                && platformMusicMuted == musicMuted)
            {
                return;
            }

            platformAllMuted = allMuted;
            platformSfxMuted = sfxMuted;
            platformMusicMuted = musicMuted;
            ApplyEffectiveSFXVolume();
            ApplyEffectiveBGMVolume();
        }

        private void BindPlatformSoundState()
        {
            GamePushService source = GamePushService.Instance;
            if (platformSoundSource != source)
            {
                if (platformSoundSource != null)
                {
                    platformSoundSource.PlatformSoundStateChanged -=
                        HandlePlatformSoundStateChanged;
                }

                platformSoundSource = source;
                if (platformSoundSource != null)
                {
                    platformSoundSource.PlatformSoundStateChanged +=
                        HandlePlatformSoundStateChanged;
                }
            }

            HandlePlatformSoundStateChanged();
        }

        private void HandlePlatformSoundStateChanged()
        {
            if (platformSoundSource == null)
                return;

            SetPlatformSoundState(
                platformSoundSource.IsPlatformSoundMuted,
                platformSoundSource.IsPlatformSfxMuted,
                platformSoundSource.IsPlatformMusicMuted);
        }

        private void ApplyEffectiveSFXVolume()
        {
            bool muted = platformAllMuted || platformSfxMuted;
            ApplyMixerVolume("SFX Volume", muted ? 0f : SFXVolume);
        }

        private void ApplyEffectiveBGMVolume()
        {
            bool muted = platformAllMuted || platformMusicMuted;
            ApplyMixerVolume("BGM Volume", muted ? 0f : BGMVolume);
        }

        private void ApplyMixerVolume(string parameter, float volume)
        {
            if (audioMixer == null)
                return;

            float decibels = volume > 0.0001f
                ? Mathf.Log10(volume) * 20f
                : -80f;
            audioMixer.SetFloat(parameter, decibels);
        }

        /// <summary>
        /// Plays the background music (BGM) with optional looping and fading effects.
        /// </summary>
        /// <param name="clip">The audio clip to play.</param>
        /// <param name="loop">Whether the clip should loop.</param>
        /// <param name="fade">Whether to apply fading effects when changing clips.</param>
        public void PlayBGM(AudioClip clip, bool loop = true, bool fade = true)
        {
            if (bgmPlaylistRoutine != null)
            {
                StopCoroutine(bgmPlaylistRoutine);
                bgmPlaylistRoutine = null;
                currentBGM = null;
            }

            if (clip == null || clip == currentBGM) return;

            currentBGM = clip;
            StartCoroutine(PlayBGMAsync(clip, loop, fade));
        }

        public void PlayBGMPlaylist()
        {
            if (bgmPlaylistRoutine != null) return;

            if (bgmPlaylist == null || !HasPlaylistClips())
            {
                _BGMPlayer.Stop();
                currentBGM = null;
                return;
            }

            bgmPlaylistRoutine = StartCoroutine(PlayBGMPlaylistAsync());
        }

        private IEnumerator PlayBGMPlaylistAsync()
        {
            int index = 0;
            var playbackCheck = new WaitForSeconds(0.1f);

            while (true)
            {
                AudioClip clip = bgmPlaylist[index];
                index = (index + 1) % bgmPlaylist.Count;

                if (clip == null)
                    continue;

                currentBGM = clip;
                yield return PlayBGMAsync(clip, false, false);
                do
                {
                    yield return playbackCheck;
                }
                while (_BGMPlayer.isPlaying || bgmPausedForSFX);
            }
        }

        private bool HasPlaylistClips()
        {
            foreach (AudioClip clip in bgmPlaylist)
                if (clip != null) return true;

            return false;
        }

        /// <summary>
        /// Plays a sound effect (SFX) with optional BGM pausing and pitch adjustment.
        /// </summary>
        /// <param name="clip">The audio clip to play.</param>
        /// <param name="pauseBGM">Whether to pause the BGM while playing the SFX.</param>
        /// <param name="pitch">The pitch of the SFX playback.</param>
        /// <param name="waitForCooldown">Whether to wait for cooldown before playing another SFX.</param>
        /// <param name="volumeScale">Per-play volume multiplier from 0 to 1.</param>
        public void PlaySFX(
            AudioClip clip,
            bool pauseBGM = false,
            float pitch = 1f,
            bool waitForCooldown = true,
            float volumeScale = 1f)
        {
            if (clip == null) return;
            if (waitForCooldown && cooldown > 0f) return;

            if (pauseBGM)
            {
                bgmPausedForSFX = true;
                _BGMPlayer.Pause();
                StartCoroutine(UnPauseBGM(clip.length));
            }

            _SFXPlayer.pitch = pitch;
            _SFXPlayer.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
            cooldown = minPlayRate;
        }

        /// <summary>
        /// Plays a sound effect (SFX) identified by an AudioID.
        /// </summary>
        /// <param name="audioID">The AudioID of the sound effect to play.</param>
        /// <param name="pauseBGM">Whether to pause the BGM while playing the SFX.</param>
        /// <param name="pitch">The pitch of the SFX playback.</param>
        /// <param name="waitForCooldown">Whether to wait for cooldown before playing another SFX.</param>
        /// <param name="volumeScale">Per-play volume multiplier from 0 to 1.</param>
        public void PlaySFX(
            AudioID audioID,
            bool pauseBGM = false,
            float pitch = 1f,
            bool waitForCooldown = true,
            float volumeScale = 1f)
        {
            if (!_SFXLookup.ContainsKey(audioID)) return;

            var audioData = _SFXLookup[audioID];
            PlaySFX(audioData.clip, pauseBGM, pitch, waitForCooldown, volumeScale);
        }

        /// <summary>
        /// Plays a random clip from a gameplay group without immediately repeating
        /// the same variation when the group contains more than one clip.
        /// </summary>
        public void PlayRandomSFX(
            SFXVariantGroup group,
            float pitch = 1f,
            bool waitForCooldown = true)
        {
            AudioID[] variants = GetVariants(group);
            if (variants == null || variants.Length == 0) return;

            int previousIndex = _lastVariantIndices.TryGetValue(group, out int lastIndex)
                ? lastIndex
                : -1;
            int nextIndex = ChooseNonRepeatingIndex(variants.Length, previousIndex);

            _lastVariantIndices[group] = nextIndex;
            PlaySFX(
                variants[nextIndex],
                false,
                pitch,
                waitForCooldown,
                toolHitVolumeScale);
        }

        public AudioClip GetSFXClip(AudioID audioID)
        {
            return _SFXLookup != null
                && _SFXLookup.TryGetValue(audioID, out AudioData audioData)
                ? audioData.clip
                : null;
        }

        /// <summary>
        /// Creates a loop source routed through the same SFX mixer as one-shots.
        /// The caller only needs to decide when the source should play or stop.
        /// </summary>
        public AudioSource CreateLoopingSFXSource(
            GameObject owner,
            AudioID audioID,
            float volume = 1f,
            bool spatial = true)
        {
            AudioClip clip = GetSFXClip(audioID);
            if (owner == null || clip == null) return null;

            AudioSource source = owner.AddComponent<AudioSource>();
            source.outputAudioMixerGroup = _SFXMixerGroup;
            source.playOnAwake = false;
            source.loop = true;
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume);
            source.spatialBlend = spatial ? 1f : 0f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = Mathf.Max(0.01f, loopSfxMinDistance);
            source.maxDistance = Mathf.Max(source.minDistance + 0.01f, loopSfxMaxDistance);
            return source;
        }

        private static int ChooseNonRepeatingIndex(int count, int previousIndex)
        {
            if (count <= 1) return 0;
            if (previousIndex < 0 || previousIndex >= count)
                return Random.Range(0, count);

            int index = Random.Range(0, count - 1);
            if (index >= previousIndex)
                index++;

            return index;
        }

        private static AudioID[] GetVariants(SFXVariantGroup group)
        {
            switch (group)
            {
                case SFXVariantGroup.AxeHit:
                    return AxeHitVariants;
                case SFXVariantGroup.PickaxeHit:
                    return PickaxeHitVariants;
                default:
                    return null;
            }
        }

        private static readonly AudioID[] AxeHitVariants =
        {
            AudioID.AxeHit1,
            AudioID.AxeHit2,
            AudioID.AxeHit3
        };

        private static readonly AudioID[] PickaxeHitVariants =
        {
            AudioID.PickaxeHit1,
            AudioID.PickaxeHit2,
            AudioID.PickaxeHit3,
            AudioID.PickaxeHit4
        };

        /// <summary>
        /// Coroutine for playing the background music (BGM) with optional fading effects.
        /// </summary>
        /// <param name="clip">The audio clip to play.</param>
        /// <param name="loop">Whether the clip should loop.</param>
        /// <param name="fade">Whether to apply fading effects when changing clips.</param>
        /// <returns>An enumerator for coroutine.</returns>
        IEnumerator PlayBGMAsync(AudioClip clip, bool loop, bool fade)
        {
            if (fade) yield return _BGMPlayer.DOFade(0, fadeDuration).WaitForCompletion();

            _BGMPlayer.clip = clip;
            _BGMPlayer.loop = loop;
            _BGMPlayer.Play();

            if (fade) yield return _BGMPlayer.DOFade(originalBGMVolume, fadeDuration).WaitForCompletion();
        }

        /// <summary>
        /// Coroutine for unpausing the background music (BGM) after a delay and applying fading effects.
        /// </summary>
        /// <param name="delay">The delay before unpausing the BGM.</param>
        /// <returns>An enumerator for coroutine.</returns>
        IEnumerator UnPauseBGM(float delay)
        {
            yield return new WaitForSeconds(delay);
            _BGMPlayer.volume = 0;
            _BGMPlayer.UnPause();
            bgmPausedForSFX = false;
            _BGMPlayer.DOFade(originalBGMVolume, fadeDuration);
        }
    }

    public enum AudioID
    {
        Pop,
        Coin,
        Cash,
        UI_Accept,
        UI_Decline,
        UI_Select,
        AxeHit1,
        AxeHit2,
        AxeHit3,
        PickaxeHit1,
        PickaxeHit2,
        PickaxeHit3,
        PickaxeHit4,
        OvenFire,
        Sawmill,
        StoneCutter,
        Swimming,
        Windmill,
        TutorialQuestPopup,
        Jump,
        ResourceDiscovery
    }

    public enum SFXVariantGroup
    {
        AxeHit,
        PickaxeHit
    }

    [System.Serializable]
    public class AudioData
    {
        public AudioID id; // Unique identifier for the audio data
        public AudioClip clip; // The audio clip associated with the audio data
    }
}
