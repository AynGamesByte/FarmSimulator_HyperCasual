using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_WEBGL || UNITY_EDITOR
using GamePush;
using GamePush.Data;
#endif

namespace CryingSnow.FarmingIsland
{
    public sealed class GamePushService : MonoBehaviour
    {
        private const float MinimumInterstitialInterval = 180f;
        private const float InitialFullscreenDelay = 30f;
        private const float AutoInterstitialCheckInterval = 1f;
        // Number variable in the GamePush dashboard; the Inspector value is a fallback.
        private const string InterstitialIntervalVariableKey = "fullscreen_interval_seconds";
        private const string DefaultCloudSaveFieldKey = "progress";
        // Must be a Number field in the GamePush Players settings.
        private const string LeaderboardExperienceFieldKey = "experience";
        public const string AutoSellProductTag = "AUTO_SELL";

        public readonly struct PaymentProductInfo
        {
            public readonly int Id;
            public readonly string Tag;
            public readonly string Name;
            public readonly string Description;
            public readonly int Price;
            public readonly string Currency;
            public readonly string CurrencySymbol;

            public PaymentProductInfo(
                int id,
                string tag,
                string name,
                string description,
                int price,
                string currency,
                string currencySymbol)
            {
                Id = id;
                Tag = tag ?? string.Empty;
                Name = name ?? string.Empty;
                Description = description ?? string.Empty;
                Price = Mathf.Max(0, price);
                Currency = currency ?? string.Empty;
                CurrencySymbol = currencySymbol ?? string.Empty;
            }

            public string GetDisplayPrice()
            {
                string symbol = string.IsNullOrWhiteSpace(CurrencySymbol)
                    ? Currency
                    : CurrencySymbol;
                if (string.IsNullOrWhiteSpace(symbol))
                    return Price.ToString();

                return $"{Price} {symbol}";
            }
        }

        public static GamePushService Instance { get; private set; }

        public bool IsReady { get; private set; }
        public bool IsPausedByGamePush => pausedByService;
        public bool IsGameplayPaused => pausedByService || platformPaused
            || applicationPaused || !applicationHasFocus
            || activeAdvertisementCount > 0;
        internal bool HasBlockingGameplayUi => blockingGameplayWindows.Count > 0;
        public bool IsPaymentCatalogReady { get; private set; }
        public bool IsPurchaseInProgress { get; private set; }
        public bool HasVerifiedAutoSellPurchase { get; private set; }
        public bool IsPlatformSoundMuted { get; private set; }
        public bool IsPlatformSfxMuted { get; private set; }
        public bool IsPlatformMusicMuted { get; private set; }

        public event Action Ready;
        public event Action InitializationFailed;
        public event Action PaymentsChanged;
        public event Action PlatformSoundStateChanged;

        [Header("Interstitial")]
        [SerializeField] private bool autoInterstitialEnabled = true;
        [SerializeField, Min(MinimumInterstitialInterval)]
        private float autoInterstitialInterval = MinimumInterstitialInterval;
        [SerializeField, Min(MinimumInterstitialInterval)]
        private float rewardedInterstitialCooldown = MinimumInterstitialInterval;

        [Header("Pause")]
        [SerializeField] private bool manageGamePause = true;
        [SerializeField] private bool pauseAudio = true;

        [Header("Cloud Save")]
        [SerializeField] private bool cloudSaveEnabled = true;
        [SerializeField] private string cloudSaveFieldKey = DefaultCloudSaveFieldKey;

#if UNITY_EDITOR
        [Header("Editor Debug")]
        [SerializeField] private bool useEditorInterstitialInterval = false;
        [SerializeField, Min(1f)] private float editorInterstitialInterval = 10f;
        [SerializeField] private bool emulateCountdownOverlayInEditor = true;
        [SerializeField] private bool simulateEditorAdPause = true;
        [SerializeField, Min(0.1f)] private float editorSimulatedAdDuration = 2f;
#endif

        private float nextAutoInterstitialTime;
        private float nextAutoInterstitialCheckTime;
        private string lastAutoInterstitialBlockReason;
        private float firstFullscreenAllowedTime;
        private bool fullscreenRequestInProgress;
        private bool normalGameplayStarted;
        private float previousTimeScale = 1f;
        private bool previousAudioPause;
        private bool pausedByService;
        private bool playerPurchasesReady;
        private bool gameplaySceneReady;
        private bool gameplaySignalActive;
        private bool applicationHasFocus = true;
        private bool applicationPaused;
        private bool platformPaused;
        private int activeAdvertisementCount;
        private int activePlatformOverlayCount;
        private bool paymentOverlayActive;
        private float nextBlockingWindowCleanupTime;
        private readonly Dictionary<int, GameObject> blockingGameplayWindows =
            new Dictionary<int, GameObject>();
        private readonly List<int> staleBlockingGameplayWindowIds =
            new List<int>();
        // Only platform purchase callbacks populate this cache. Local save
        // entitlements are deliberately not treated as verified receipts.
        private readonly HashSet<string> confirmedPermanentPurchases =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

#if UNITY_WEBGL || UNITY_EDITOR
        private sealed class PlayerSyncRequest
        {
            public string CloudSaveJson;
            public bool ForceOverride;
            public bool CloudOnly;
            public Action<bool> OnCompleted;
        }

        private readonly List<FetchProducts> paymentProducts =
            new List<FetchProducts>();
        private readonly List<FetchPlayerPurchases> playerPurchases =
            new List<FetchPlayerPurchases>();
        private readonly Queue<PlayerSyncRequest> playerSyncQueue =
            new Queue<PlayerSyncRequest>();
        private PlayerSyncRequest activePlayerSync;
        private Coroutine editorSyncCompletionCoroutine;
        private Coroutine consumableRecoveryCoroutine;
        private Coroutine gameReadyCoroutine;
        private bool gameReadySent;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;

            var gameObject = new GameObject(nameof(GamePushService));
            gameObject.AddComponent<GamePushService>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            applicationHasFocus = Application.isFocused;
            firstFullscreenAllowedTime = Time.unscaledTime + InitialFullscreenDelay;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            SceneManager.activeSceneChanged += HandleActiveSceneChanged;

            GP_Init.OnReady += HandleReady;
            GP_Init.OnError += HandleError;

            GP_Game.OnPause += HandlePlatformPause;
            GP_Game.OnResume += HandlePlatformResume;

            GP_Ads.OnFullscreenStart += HandleAdvertisementStart;
            GP_Ads.OnFullscreenClose += HandleAdClose;
            GP_Ads.OnPreloaderStart += HandleAdvertisementStart;
            GP_Ads.OnPreloaderClose += HandleAdClose;
            GP_Ads.OnRewardedStart += HandleAdvertisementStart;
            GP_Ads.OnRewardedClose += HandleAdClose;

            GP_Leaderboard.OnLeaderboardOpen += HandlePlatformOverlayOpen;
            GP_Leaderboard.OnLeaderboardClose += HandlePlatformOverlayClose;
            GP_Achievements.OnAchievementsOpen += HandlePlatformOverlayOpen;
            GP_Achievements.OnAchievementsClose += HandlePlatformOverlayClose;
            GP_Channels.OnOpenChat += HandlePlatformOverlayOpen;
            GP_Channels.OnCloseChat += HandlePlatformOverlayClose;
            GP_Channels.OnOpenChatError += HandlePlatformOverlayClose;

            GP_Sounds.OnMute += RefreshPlatformSoundState;
            GP_Sounds.OnUnmute += RefreshPlatformSoundState;
            GP_Sounds.OnMuteSFX += RefreshPlatformSoundState;
            GP_Sounds.OnUnmuteSFX += RefreshPlatformSoundState;
            GP_Sounds.OnMuteMusic += RefreshPlatformSoundState;
            GP_Sounds.OnUnmuteMusic += RefreshPlatformSoundState;

            GP_Payments.OnFetchProducts += HandlePaymentProducts;
            GP_Payments.OnFetchProductsError += HandlePaymentProductsError;
            GP_Payments.OnFetchPlayerPurchases += HandlePlayerPurchases;

            GP_Player.OnSyncComplete += HandlePlayerSyncComplete;
            GP_Player.OnSyncError += HandlePlayerSyncError;

            if (GP_Init.isReady)
            {
                HandleReady();
            }
#endif
        }

        private void OnDisable()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
            StopGameplaySignal();

            GP_Init.OnReady -= HandleReady;
            GP_Init.OnError -= HandleError;

            GP_Game.OnPause -= HandlePlatformPause;
            GP_Game.OnResume -= HandlePlatformResume;

            GP_Ads.OnFullscreenStart -= HandleAdvertisementStart;
            GP_Ads.OnFullscreenClose -= HandleAdClose;
            GP_Ads.OnPreloaderStart -= HandleAdvertisementStart;
            GP_Ads.OnPreloaderClose -= HandleAdClose;
            GP_Ads.OnRewardedStart -= HandleAdvertisementStart;
            GP_Ads.OnRewardedClose -= HandleAdClose;

            GP_Leaderboard.OnLeaderboardOpen -= HandlePlatformOverlayOpen;
            GP_Leaderboard.OnLeaderboardClose -= HandlePlatformOverlayClose;
            GP_Achievements.OnAchievementsOpen -= HandlePlatformOverlayOpen;
            GP_Achievements.OnAchievementsClose -= HandlePlatformOverlayClose;
            GP_Channels.OnOpenChat -= HandlePlatformOverlayOpen;
            GP_Channels.OnCloseChat -= HandlePlatformOverlayClose;
            GP_Channels.OnOpenChatError -= HandlePlatformOverlayClose;

            GP_Sounds.OnMute -= RefreshPlatformSoundState;
            GP_Sounds.OnUnmute -= RefreshPlatformSoundState;
            GP_Sounds.OnMuteSFX -= RefreshPlatformSoundState;
            GP_Sounds.OnUnmuteSFX -= RefreshPlatformSoundState;
            GP_Sounds.OnMuteMusic -= RefreshPlatformSoundState;
            GP_Sounds.OnUnmuteMusic -= RefreshPlatformSoundState;

            GP_Payments.OnFetchProducts -= HandlePaymentProducts;
            GP_Payments.OnFetchProductsError -= HandlePaymentProductsError;
            GP_Payments.OnFetchPlayerPurchases -= HandlePlayerPurchases;

            GP_Player.OnSyncComplete -= HandlePlayerSyncComplete;
            GP_Player.OnSyncError -= HandlePlayerSyncError;

            if (editorSyncCompletionCoroutine != null)
            {
                StopCoroutine(editorSyncCompletionCoroutine);
                editorSyncCompletionCoroutine = null;
            }

            if (consumableRecoveryCoroutine != null)
            {
                StopCoroutine(consumableRecoveryCoroutine);
                consumableRecoveryCoroutine = null;
            }

            if (gameReadyCoroutine != null)
            {
                StopCoroutine(gameReadyCoroutine);
                gameReadyCoroutine = null;
            }

            FailQueuedPlayerSyncs();
#endif
        }

        private void Update()
        {
            if (blockingGameplayWindows.Count > 0
                && Time.unscaledTime >= nextBlockingWindowCleanupTime)
            {
                nextBlockingWindowCleanupTime = Time.unscaledTime + 0.25f;
                if (RemoveStaleBlockingGameplayWindows())
                    RefreshGameplayLifecycle();
            }

            if (!autoInterstitialEnabled || !IsReady
                || Time.unscaledTime < nextAutoInterstitialCheckTime)
                return;

            nextAutoInterstitialCheckTime =
                Time.unscaledTime + AutoInterstitialCheckInterval;

            if (!normalGameplayStarted)
            {
                LogAutoInterstitialBlock("tutorial is not complete");
                return;
            }

            if (Time.unscaledTime < nextAutoInterstitialTime)
                return;

            if (fullscreenRequestInProgress)
            {
                LogAutoInterstitialBlock("waiting for fullscreen close callback");
                return;
            }

            if (!gameplaySignalActive)
            {
                LogAutoInterstitialBlock(
                    $"gameplay inactive: sceneReady={gameplaySceneReady}, "
                    + $"focus={applicationHasFocus}, appPaused={applicationPaused}, "
                    + $"platformPaused={platformPaused}, ads={activeAdvertisementCount}, "
                    + $"overlays={activePlatformOverlayCount}, "
                    + $"payment={paymentOverlayActive}, windows={blockingGameplayWindows.Count}");
                return;
            }

            if (TryShowTimerInterstitial())
            {
                lastAutoInterstitialBlockReason = null;
                Debug.Log("[GamePush Ads] Timer fullscreen requested (with countdown).");
            }
            else
            {
                LogAutoInterstitialBlock("SDK fullscreen unavailable or another ad is playing");
            }
        }

        private void LogAutoInterstitialBlock(string reason)
        {
            if (string.Equals(lastAutoInterstitialBlockReason, reason,
                StringComparison.Ordinal))
                return;

            lastAutoInterstitialBlockReason = reason;
            Debug.Log($"[GamePush Ads] Timer fullscreen blocked: {reason}.");
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            applicationHasFocus = hasFocus;
            RefreshGameplayLifecycle();
            RefreshGamePause();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            applicationPaused = pauseStatus;
            RefreshGameplayLifecycle();
            RefreshGamePause();
        }

        /// <summary>
        /// Registers authored modal UI as a gameplay blocker. UI code reports
        /// visibility here; only this service talks to the GamePush lifecycle.
        /// </summary>
        public void SetBlockingGameplayUiVisible(
            GameObject window,
            bool isVisible)
        {
            if (window == null)
                return;

            int id = window.GetInstanceID();
            bool changed;
            if (isVisible)
            {
                changed = !blockingGameplayWindows.ContainsKey(id);
                blockingGameplayWindows[id] = window;
            }
            else
            {
                changed = blockingGameplayWindows.Remove(id);
            }

            if (changed)
                RefreshGameplayLifecycle();
        }

        public void SetAutoInterstitialEnabled(bool isEnabled)
        {
            autoInterstitialEnabled = isEnabled;

            if (isEnabled && normalGameplayStarted)
            {
                ScheduleNextAutoInterstitial();
            }
            else
            {
                nextAutoInterstitialTime = float.PositiveInfinity;
            }
        }

        /// <summary>
        /// Enables the interstitial timer only after the tutorial has ended
        /// and normal gameplay has begun. The quest manager refreshes this
        /// gate after loading progress and when the final tutorial quest ends.
        /// </summary>
        public void SetNormalGameplayStarted(bool started)
        {
            if (normalGameplayStarted == started)
                return;

            normalGameplayStarted = started;

            if (started)
            {
                firstFullscreenAllowedTime = Mathf.Max(
                    firstFullscreenAllowedTime,
                    Time.unscaledTime + InitialFullscreenDelay);
            }

            if (started && autoInterstitialEnabled && IsReady)
            {
                ScheduleNextAutoInterstitial();
            }
            else
                nextAutoInterstitialTime = float.PositiveInfinity;
        }

        public bool TryShowTimerInterstitial()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!autoInterstitialEnabled
                || !normalGameplayStarted
                || !gameplaySignalActive
                || fullscreenRequestInProgress
                || Time.unscaledTime < nextAutoInterstitialTime
                || !CanShowTimerInterstitial())
                return false;

            return BeginFullscreenRequest(showCountdownOverlay: true);
#else
            return false;
#endif
        }

        public bool TryShowInterstitial()
        {
            return TryShowTimerInterstitial();
        }

        public bool TryShowRewarded(string rewardTag, Action<string> onReward, Action<bool> onClose = null)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!CanShowRewardedAd()) return false;

            GP_Ads.ShowRewarded(
                rewardTag,
                onRewardedReward: onReward,
                onRewardedClose: success =>
                {
                    onClose?.Invoke(success);
                    ScheduleNextAutoInterstitial(
                        GetRewardedInterstitialCooldown());
                });

            return true;
#else
            return false;
#endif
        }

        public bool CanShowRewardedAd()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return AreRewardedAdsAvailable() && !IsAnyAdPlaying();
#else
            return false;
#endif
        }

        public bool AreRewardedAdsAvailable()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return IsReady && GP_Ads.IsRewardedAvailable();
#else
            return false;
#endif
        }

        public bool AreFullscreenAdsAvailable()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return IsReady && GP_Ads.IsFullscreenAvailable();
#else
            return false;
#endif
        }

        public bool ArePaymentsAvailable()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return IsReady && GP_Payments.IsPaymentsAvailable();
#else
            return false;
#endif
        }

        public bool ShouldUseDiamondPaymentFallback()
        {
            return IsReady && !ArePaymentsAvailable();
        }

        /// <summary>
        /// Retained for callers that report a safe break in gameplay.
        /// </summary>
        public bool NotifySafeInterstitialBreak()
        {
            return TryShowTimerInterstitial();
        }

        public bool TryGetAutoSellProduct(out PaymentProductInfo info)
        {
            return TryGetPaymentProduct(AutoSellProductTag, out info);
        }

        public bool TryGetPaymentProduct(
            string productTag,
            out PaymentProductInfo info)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(productTag))
            {
                info = default;
                return false;
            }

            for (int i = 0; i < paymentProducts.Count; i++)
            {
                FetchProducts product = paymentProducts[i];
                if (product == null
                    || !string.Equals(
                        product.tag,
                        productTag,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                info = new PaymentProductInfo(
                    product.id,
                    product.tag,
                    product.name,
                    product.description,
                    product.price,
                    product.currency,
                    product.currencySymbol);
                return true;
            }
#endif

            info = default;
            return false;
        }

        /// <summary>
        /// Purchases a repeatable GamePush product, asks the caller to grant
        /// and durably save its reward, and only then consumes the receipt.
        /// An unconsumed receipt from an interrupted attempt resumes the same
        /// delivery instead of opening another checkout.
        /// </summary>
        public bool TryPurchaseConsumable(
            string productTag,
            Func<Action<bool>, bool> beginDelivery,
            Action<bool> onCompleted = null)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(productTag)
                || beginDelivery == null
                || !ArePaymentsAvailable()
                || IsPurchaseInProgress
                || !TryGetPaymentProduct(productTag, out _))
            {
                return false;
            }

            IsPurchaseInProgress = true;
            PaymentsChanged?.Invoke();

            bool completed = false;
            bool deliveryStarted = false;
            bool consumptionStarted = false;
            void Complete(bool success)
            {
                if (completed)
                    return;

                completed = true;
                if (success)
                    RemoveConsumedPurchase(productTag);

                CompletePurchase(success, onCompleted);
            }

            void ConsumeAfterDelivery(bool deliverySaved)
            {
                if (completed || !deliverySaved)
                {
                    Complete(false);
                    return;
                }

                if (consumptionStarted)
                    return;

                consumptionStarted = true;
                GP_Payments.Consume(
                    productTag,
                    _ =>
                    {
                        try
                        {
                            SpecialGoodsPurchaseRecovery
                                .CompleteConsumedPurchase(productTag);
                        }
                        finally
                        {
                            Complete(true);
                        }
                    },
                    () => Complete(false));
            }

            void Deliver()
            {
                if (completed || deliveryStarted)
                    return;

                deliveryStarted = true;
                bool started;
                try
                {
                    started = beginDelivery(ConsumeAfterDelivery);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    started = false;
                }

                if (!started)
                    Complete(false);
            }

            if (HasPlayerPurchase(productTag))
            {
                Deliver();
                return true;
            }

            SetPaymentOverlayActive(true);
            GP_Payments.Purchase(
                productTag,
                _ =>
                {
                    SetPaymentOverlayActive(false);
                    Deliver();
                },
                () =>
                {
                    SetPaymentOverlayActive(false);
                    Complete(false);
                });
            return true;
#else
            return false;
#endif
        }

        public bool TryResumeConsumablePurchase(
            string productTag,
            Func<Action<bool>, bool> beginDelivery,
            Action<bool> onCompleted = null)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(productTag)
                || beginDelivery == null
                || IsPurchaseInProgress
                || !HasPlayerPurchase(productTag))
            {
                return false;
            }

            IsPurchaseInProgress = true;
            PaymentsChanged?.Invoke();

            bool completed = false;
            bool consumptionStarted = false;
            void Complete(bool success)
            {
                if (completed)
                    return;

                completed = true;
                if (success)
                    RemoveConsumedPurchase(productTag);

                CompletePurchase(success, onCompleted);
            }

            void ConsumeAfterDelivery(bool deliverySaved)
            {
                if (completed || !deliverySaved)
                {
                    Complete(false);
                    return;
                }

                if (consumptionStarted)
                    return;

                consumptionStarted = true;
                GP_Payments.Consume(
                    productTag,
                    _ =>
                    {
                        try
                        {
                            SpecialGoodsPurchaseRecovery
                                .CompleteConsumedPurchase(productTag);
                        }
                        finally
                        {
                            Complete(true);
                        }
                    },
                    () => Complete(false));
            }

            bool started;
            try
            {
                started = beginDelivery(ConsumeAfterDelivery);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                started = false;
            }

            if (!started)
                Complete(false);

            return true;
#else
            return false;
#endif
        }

        public void RefreshPayments()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady)
                return;

            GP_Payments.Fetch();
#endif
        }

        /// <summary>
        /// Returns platform-confirmed ownership by receipt tag or catalog ID,
        /// including a successful checkout in this session. It does not read
        /// local gameplay unlock flags. Call this for permanent products only.
        /// </summary>
        public bool HasVerifiedPermanentPurchase(string productTag)
        {
            if (string.IsNullOrWhiteSpace(productTag))
                return false;

            if (confirmedPermanentPurchases.Contains(productTag))
                return true;

#if UNITY_WEBGL || UNITY_EDITOR
            return HasPlayerPurchase(productTag);
#else
            return false;
#endif
        }

        public bool HasUnconsumedPurchase(string productTag)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return !string.IsNullOrWhiteSpace(productTag)
                && HasPlayerPurchase(productTag);
#else
            return false;
#endif
        }

        /// <summary>
        /// Buys a permanent product without consuming it, so GamePush can
        /// restore it after reload or on another device. Existing verified
        /// ownership completes successfully without opening another checkout.
        /// </summary>
        public bool TryPurchasePermanent(
            string productTag,
            Action<bool> onCompleted = null)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(productTag) || IsPurchaseInProgress)
                return false;

            bool alreadyOwned = HasVerifiedPermanentPurchase(productTag);
            if (!alreadyOwned
                && (!ArePaymentsAvailable()
                    || !TryGetPaymentProduct(productTag, out _)))
            {
                return false;
            }

            IsPurchaseInProgress = true;
            PaymentsChanged?.Invoke();

            bool completed = false;
            void Complete(bool success)
            {
                if (completed)
                    return;

                completed = true;
                CompletePurchase(success, result =>
                {
                    if (result)
                    {
                        confirmedPermanentPurchases.Add(productTag);
                        if (string.Equals(productTag, AutoSellProductTag,
                            StringComparison.OrdinalIgnoreCase))
                        {
                            HasVerifiedAutoSellPurchase = true;
                        }
                    }

                    // Keep the global purchase lock through both reward
                    // delivery and entitlement recovery/save.
                    try
                    {
                        onCompleted?.Invoke(result);
                    }
                    finally
                    {
                        if (result)
                            ApplyKnownPurchaseEntitlements();
                    }
                });
            }

            if (alreadyOwned)
            {
                Complete(true);
                return true;
            }

            SetPaymentOverlayActive(true);
            GP_Payments.Purchase(
                productTag,
                _ =>
                {
                    SetPaymentOverlayActive(false);
                    Complete(true);
                },
                () =>
                {
                    SetPaymentOverlayActive(false);
                    Complete(false);
                });
            return true;
#else
            return false;
#endif
        }

        public bool TryPurchaseAutoSell(Action<bool> onCompleted = null)
        {
            if (HasVerifiedAutoSellPurchase
                || (IslandManager.Instance != null
                    && IslandManager.Instance.IsAutoSellUnlocked))
            {
                onCompleted?.Invoke(true);
                return true;
            }

            return TryPurchasePermanent(AutoSellProductTag, onCompleted);
        }

        private void CompletePurchase(
            bool success,
            Action<bool> onCompleted)
        {
            try
            {
                onCompleted?.Invoke(success);
            }
            finally
            {
                SetPaymentOverlayActive(false);
                IsPurchaseInProgress = false;
                PaymentsChanged?.Invoke();
                RefreshPayments();
            }
        }

        public void ApplyKnownPurchaseEntitlements()
        {
            if (IslandManager.Instance == null)
                return;

            if (HasVerifiedAutoSellPurchase)
                IslandManager.Instance.GrantAutoSellEntitlement();

            SpecialGoodsPurchaseRecovery.RestorePermanentPurchases(this);
            CustomizationPurchaseRecovery.RestorePermanentPurchases(this);
        }

        public void OpenLeaderboard(
            string orderBy = "score,experience",
            string order = "DESC",
            string withMe = "none",
            int limit = 10,
            int showNearest = 5,
            string includeFields = "",
            string displayFields = "score,experience")
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady) return;

            GP_Leaderboard.Open(
                orderBy,
                ParseOrder(order),
                limit,
                showNearest,
                ParseWithMe(withMe),
                includeFields,
                displayFields);
#endif
        }

        public void OpenAchievements(Action onOpen = null, Action onClose = null)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady) return;

            GP_Achievements.Open(onOpen, onClose);
#endif
        }

        public bool IsMainChatEnabled()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return IsReady && GP_Channels.IsMainChatEnabled();
#else
            return false;
#endif
        }

        public void OpenMainChat(Action onOpen = null, Action onClose = null, Action onOpenError = null)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady)
            {
                onOpenError?.Invoke();
                return;
            }

            if (!GP_Channels.IsMainChatEnabled())
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning("GamePushService: main chat is not enabled in GamePush settings.");
#endif
                onOpenError?.Invoke();
                return;
            }

            GP_Channels.OpenChat(onOpen, onClose, onOpenError);
#else
            onOpenError?.Invoke();
#endif
        }

        public void UnlockAchievement(string idOrTag, Action<string> onUnlock = null, Action<string> onError = null)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady || string.IsNullOrWhiteSpace(idOrTag)) return;

            GP_Achievements.Unlock(idOrTag, onUnlock, onError);
#endif
        }

        public void SetAchievementProgress(string idOrTag, int progress, Action<string> onProgress = null, Action onError = null)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady || string.IsNullOrWhiteSpace(idOrTag)) return;

            GP_Achievements.SetProgress(idOrTag, progress, onProgress, onError);
#endif
        }

        public bool HasAchievement(string idOrTag)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return IsReady && !string.IsNullOrWhiteSpace(idOrTag) && GP_Achievements.Has(idOrTag);
#else
            return false;
#endif
        }

        public int GetAchievementProgress(string idOrTag)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return IsReady && !string.IsNullOrWhiteSpace(idOrTag) ? GP_Achievements.GetProgress(idOrTag) : 0;
#else
            return 0;
#endif
        }

        public void SetScore(int score)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady) return;

            GP_Player.SetScore(score);
#endif
        }

        public void SetLeaderboardExperience(int experience)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady) return;

            GP_Player.Set(LeaderboardExperienceFieldKey, Mathf.Max(0, experience));
#endif
        }

        public bool IsLeaderboardProgressCurrent(int level, int experience)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return IsReady
                && Mathf.Approximately(GP_Player.GetScore(), level)
                && GP_Player.GetInt(LeaderboardExperienceFieldKey)
                    == Mathf.Max(0, experience);
#else
            return false;
#endif
        }

        public void AddScore(int score)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady) return;

            GP_Player.AddScore(score);
#endif
        }

        public void SyncPlayer(bool forceOverride = false, Action<bool> onCompleted = null)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady)
            {
                onCompleted?.Invoke(false);
                return;
            }

            EnqueuePlayerSync(new PlayerSyncRequest
            {
                ForceOverride = forceOverride,
                CloudOnly = true,
                OnCompleted = onCompleted
            });
#else
            onCompleted?.Invoke(false);
#endif
        }

        public bool TryGetCloudSaveJson(out string json)
        {
            json = string.Empty;

#if UNITY_WEBGL || UNITY_EDITOR
            if (!CanUseCloudSave()) return false;

            json = GP_Player.GetString(cloudSaveFieldKey);
            return !string.IsNullOrWhiteSpace(json);
#else
            return false;
#endif
        }

        public bool TryGetCloudPlayerId(out int playerId)
        {
            playerId = 0;

#if UNITY_WEBGL || UNITY_EDITOR
            if (!CanUseCloudSave()) return false;

            try
            {
                playerId = GP_Player.GetID();
                return playerId > 0;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"GamePushService: failed to read player id: "
                    + exception.Message);
                playerId = 0;
                return false;
            }
#else
            return false;
#endif
        }

        public bool TryGetServerUtcTicks(out long utcTicks)
        {
            if (!CanUseCloudSave())
            {
                utcTicks = 0L;
                return false;
            }

            return TryGetGamePushUtcTicks(out utcTicks);
        }

        private bool TryGetGamePushUtcTicks(out long utcTicks)
        {
            utcTicks = 0L;

#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady) return false;

            try
            {
                DateTime serverTime = GP_Server.Time();
                DateTime utcTime = serverTime.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(serverTime, DateTimeKind.Utc)
                    : serverTime.ToUniversalTime();
                utcTicks = utcTime.Ticks;
                return utcTicks > 0L;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"GamePushService: failed to read server time: "
                    + exception.Message);
                utcTicks = 0L;
                return false;
            }
#else
            return false;
#endif
        }

        public static DateTime GetCurrentUtcTime()
        {
            GamePushService service = Instance;
            return service != null && service.TryGetGamePushUtcTicks(out long utcTicks)
                ? new DateTime(utcTicks, DateTimeKind.Utc)
                : DateTime.UtcNow;
        }

        public bool SaveCloudJson(
            string json,
            bool forceOverride = false,
            Action<bool> onCompleted = null)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!CanUseCloudSave() || string.IsNullOrWhiteSpace(json)) return false;

            EnqueuePlayerSync(new PlayerSyncRequest
            {
                CloudSaveJson = json,
                ForceOverride = forceOverride,
                CloudOnly = true,
                OnCompleted = onCompleted
            });
            return true;
#else
            return false;
#endif
        }

        public bool CanShowTimerInterstitial()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return CanShowFullscreenNow();
#else
            return false;
#endif
        }

        public bool IsCountdownOverlayEnabled()
        {
#if UNITY_WEBGL || UNITY_EDITOR
#if UNITY_EDITOR
            if (emulateCountdownOverlayInEditor) return true;
#endif
            return IsReady && GP_Ads.IsCountdownOverlayEnabled();
#else
            return false;
#endif
        }

        public bool CanShowFullscreenBeforeGameplay()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return IsReady && GP_Ads.CanShowFullscreenBeforeGamePlay();
#else
            return false;
#endif
        }

        public string GetPlatformType()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return IsReady ? GP_Platform.TypeAsString() : string.Empty;
#else
            return string.Empty;
#endif
        }

        private void HandleReady()
        {
            if (IsReady) return;

            IsReady = true;
            if (ProjectData.GAMEREADY_AUTOCALL)
                gameReadySent = true;
            RefreshPlatformSoundState();
            if (normalGameplayStarted)
                ScheduleNextAutoInterstitial();
            PaymentsChanged?.Invoke();
            RefreshPayments();
            Ready?.Invoke();
            ScheduleGameReady();
        }

#if UNITY_WEBGL || UNITY_EDITOR
        private void ScheduleGameReady()
        {
            if (gameReadyCoroutine != null)
                return;

            gameReadyCoroutine =
                StartCoroutine(SendGameReadyWhenGameplayIsReady());
        }

        private IEnumerator SendGameReadyWhenGameplayIsReady()
        {
            // Ready subscribers can replace the local save with a newer cloud
            // save and reload the scene. Let that reconciliation run first.
            yield return null;

            while (IsReady)
            {
                if (!IsGameplayReady())
                {
                    yield return null;
                    continue;
                }

                // Ensure the initialized UI has reached a rendered frame, then
                // re-check in case cloud reconciliation reloaded the scene.
                yield return new WaitForEndOfFrame();
                if (!IsGameplayReady())
                    continue;

                if (!gameReadySent)
                {
                    gameReadySent = true;
                    GP_Game.GameReady();
                }

                gameplaySceneReady = true;
                gameReadyCoroutine = null;
                RefreshGameplayLifecycle();
                yield break;
            }

            gameReadyCoroutine = null;
        }

        private void HandleActiveSceneChanged(Scene _, Scene __)
        {
            gameplaySceneReady = false;
            blockingGameplayWindows.Clear();
            RefreshGameplayLifecycle();

            if (IsReady)
                ScheduleGameReady();
        }

        private static bool IsGameplayReady()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            IslandManager islandManager = IslandManager.Instance;
            UIManager uiManager = UIManager.Instance;
            PlayerController player =
                UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            Inventory inventory = player != null ? player.Inventory : null;

            return activeScene.IsValid()
                && activeScene.isLoaded
                && islandManager != null
                && islandManager.isActiveAndEnabled
                && islandManager.gameObject.scene == activeScene
                && islandManager.IsGameDataLoaded
                && uiManager != null
                && uiManager.isActiveAndEnabled
                && uiManager.gameObject.scene == activeScene
                && uiManager.IsInitialized
                && player != null
                && player.isActiveAndEnabled
                && player.gameObject.scene == activeScene
                && player.IsControllable
                && inventory != null
                && inventory.IsInitialized;
        }

        private void EnqueuePlayerSync(PlayerSyncRequest request)
        {
            if (request == null)
                return;

            playerSyncQueue.Enqueue(request);
            StartNextPlayerSync();
        }

        private void StartNextPlayerSync()
        {
            if (activePlayerSync != null || playerSyncQueue.Count == 0)
                return;

            activePlayerSync = playerSyncQueue.Dequeue();
            if (!string.IsNullOrWhiteSpace(activePlayerSync.CloudSaveJson))
            {
                GP_Player.Set(
                    cloudSaveFieldKey,
                    activePlayerSync.CloudSaveJson);
            }

            if (activePlayerSync.CloudOnly)
            {
                GP_Player.Sync(
                    SyncStorageType.cloud,
                    activePlayerSync.ForceOverride);
            }
            else
            {
                GP_Player.Sync(activePlayerSync.ForceOverride);
            }

#if UNITY_EDITOR
            if (editorSyncCompletionCoroutine != null)
                StopCoroutine(editorSyncCompletionCoroutine);
            editorSyncCompletionCoroutine =
                StartCoroutine(CompleteEditorPlayerSyncNextFrame());
#endif
        }

#if UNITY_EDITOR
        private IEnumerator CompleteEditorPlayerSyncNextFrame()
        {
            yield return null;
            editorSyncCompletionCoroutine = null;
            HandlePlayerSyncComplete();
        }
#endif

        private void HandlePlayerSyncComplete()
        {
            CompleteActivePlayerSync(true);
        }

        private void HandlePlayerSyncError()
        {
            CompleteActivePlayerSync(false);
        }

        private void CompleteActivePlayerSync(bool success)
        {
            PlayerSyncRequest completed = activePlayerSync;
            if (completed == null)
                return;

            activePlayerSync = null;
            try
            {
                completed.OnCompleted?.Invoke(success);
            }
            finally
            {
                StartNextPlayerSync();
            }
        }

        private void FailQueuedPlayerSyncs()
        {
            PlayerSyncRequest active = activePlayerSync;
            activePlayerSync = null;
            active?.OnCompleted?.Invoke(false);

            while (playerSyncQueue.Count > 0)
                playerSyncQueue.Dequeue().OnCompleted?.Invoke(false);
        }

        private bool HasPlayerPurchase(string productTag)
        {
            int productId = GetPaymentProductId(productTag);
            for (int i = 0; i < playerPurchases.Count; i++)
            {
                if (PurchaseMatches(playerPurchases[i], productTag, productId))
                    return true;
            }

            return false;
        }

        private int GetPaymentProductId(string productTag)
        {
            int productId = 0;
            for (int i = 0; i < paymentProducts.Count; i++)
            {
                FetchProducts product = paymentProducts[i];
                if (product != null
                    && string.Equals(
                        product.tag,
                        productTag,
                        StringComparison.OrdinalIgnoreCase))
                {
                    productId = product.id;
                    break;
                }
            }

            return productId;
        }

        private static bool PurchaseMatches(
            FetchPlayerPurchases purchase,
            string productTag,
            int productId)
        {
            if (purchase == null)
                return false;

            bool tagMatches = !string.IsNullOrWhiteSpace(purchase.tag)
                && string.Equals(purchase.tag, productTag,
                    StringComparison.OrdinalIgnoreCase);
            bool idMatches = productId > 0 && purchase.productId == productId;
            return tagMatches || idMatches;
        }

        private void RemoveConsumedPurchase(string productTag)
        {
            // Do not reuse a stale owned entry for an immediate repeat click
            // while the asynchronous post-purchase Fetch is still in flight.
            int productId = GetPaymentProductId(productTag);
            for (int i = playerPurchases.Count - 1; i >= 0; i--)
            {
                if (PurchaseMatches(playerPurchases[i], productTag, productId))
                    playerPurchases.RemoveAt(i);
            }
        }

        private void HandlePaymentProducts(List<FetchProducts> products)
        {
            paymentProducts.Clear();
            if (products != null)
            {
                for (int i = 0; i < products.Count; i++)
                {
                    if (products[i] != null)
                        paymentProducts.Add(products[i]);
                }
            }

            IsPaymentCatalogReady = true;
            RestoreKnownPurchases();
            PaymentsChanged?.Invoke();
        }

        private void HandlePaymentProductsError()
        {
            IsPaymentCatalogReady = true;
            RestoreKnownPurchases();
            PaymentsChanged?.Invoke();
        }

        private void HandlePlayerPurchases(
            List<FetchPlayerPurchases> purchases)
        {
            playerPurchases.Clear();
            if (purchases != null)
            {
                for (int i = 0; i < purchases.Count; i++)
                {
                    if (purchases[i] != null)
                        playerPurchases.Add(purchases[i]);
                }
            }

            playerPurchasesReady = true;
            RestoreKnownPurchases();
            PaymentsChanged?.Invoke();
        }

        private void RestoreKnownPurchases()
        {
            if (HasVerifiedPermanentPurchase(AutoSellProductTag))
                HasVerifiedAutoSellPurchase = true;

            ApplyKnownPurchaseEntitlements();
            if (playerPurchasesReady)
                ScheduleConsumablePurchaseRecovery();
        }

        private void ScheduleConsumablePurchaseRecovery()
        {
            if (consumableRecoveryCoroutine != null)
                return;

            consumableRecoveryCoroutine =
                StartCoroutine(RestoreConsumablePurchasesWhenReady());
        }

        private IEnumerator RestoreConsumablePurchasesWhenReady()
        {
            while (true)
            {
                IslandManager manager = IslandManager.Instance;
                PlayerController player =
                    FindFirstObjectByType<PlayerController>();
                Inventory inventory = player != null
                    ? player.Inventory
                    : null;

                if (manager != null
                    && manager.IsGameDataLoaded
                    && playerPurchasesReady
                    && inventory != null
                    && inventory.IsInitialized)
                {
                    consumableRecoveryCoroutine = null;
                    SpecialGoodsPurchaseRecovery
                        .RestoreConsumablePurchases(this, inventory);
                    yield break;
                }

                yield return new WaitForSecondsRealtime(0.25f);
            }
        }
#endif

        private void HandleError()
        {
            InitializationFailed?.Invoke();
        }

        private void RefreshPlatformSoundState()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady)
                return;

            bool allMuted = GP_Sounds.IsMuted(SoundType.All);
            bool sfxMuted = GP_Sounds.IsMuted(SoundType.SFX);
            bool musicMuted = GP_Sounds.IsMuted(SoundType.Music);
            if (IsPlatformSoundMuted == allMuted
                && IsPlatformSfxMuted == sfxMuted
                && IsPlatformMusicMuted == musicMuted)
            {
                return;
            }

            IsPlatformSoundMuted = allMuted;
            IsPlatformSfxMuted = sfxMuted;
            IsPlatformMusicMuted = musicMuted;
            PlatformSoundStateChanged?.Invoke();
#endif
        }

        private void HandlePlatformPause()
        {
            platformPaused = true;
            RefreshGameplayLifecycle();
            RefreshGamePause();
        }

        private void HandlePlatformResume()
        {
            platformPaused = false;
            RefreshGameplayLifecycle();
            RefreshGamePause();
        }

        private void HandleAdvertisementStart()
        {
            activeAdvertisementCount++;
            RefreshGameplayLifecycle();
            RefreshGamePause();
        }

        private void HandlePlatformOverlayOpen()
        {
            activePlatformOverlayCount++;
            RefreshGameplayLifecycle();
        }

        private void HandlePlatformOverlayClose()
        {
            activePlatformOverlayCount = Mathf.Max(
                0,
                activePlatformOverlayCount - 1);
            RefreshGameplayLifecycle();
        }

        private void SetPaymentOverlayActive(bool isActive)
        {
            if (paymentOverlayActive == isActive)
                return;

            paymentOverlayActive = isActive;
            RefreshGameplayLifecycle();
        }

        private void HandleInterstitialClose(bool success)
        {
            fullscreenRequestInProgress = false;
            Debug.Log($"[GamePush Ads] Fullscreen closed: success={success}.");
            ScheduleNextAutoInterstitial();
            RefreshGamePause();
        }

        private void HandleAdClose(bool success)
        {
            activeAdvertisementCount = Mathf.Max(
                0,
                activeAdvertisementCount - 1);
            RefreshGameplayLifecycle();
            RefreshGamePause();
        }

        private void RefreshGameplayLifecycle()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            RemoveStaleBlockingGameplayWindows();

            bool shouldBeActive = IsReady
                && gameReadySent
                && gameplaySceneReady
                && applicationHasFocus
                && !applicationPaused
                && !platformPaused
                && activeAdvertisementCount == 0
                && activePlatformOverlayCount == 0
                && !paymentOverlayActive
                && blockingGameplayWindows.Count == 0;

            if (shouldBeActive == gameplaySignalActive)
                return;

            gameplaySignalActive = shouldBeActive;
            if (shouldBeActive)
                GP_Game.GameplayStart();
            else
                GP_Game.GameplayStop();
#endif
        }

        private void StopGameplaySignal()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!gameplaySignalActive)
                return;

            gameplaySignalActive = false;
            GP_Game.GameplayStop();
#endif
        }

        private bool RemoveStaleBlockingGameplayWindows()
        {
            staleBlockingGameplayWindowIds.Clear();
            foreach (KeyValuePair<int, GameObject> entry
                in blockingGameplayWindows)
            {
                if (entry.Value == null || !entry.Value.activeInHierarchy)
                    staleBlockingGameplayWindowIds.Add(entry.Key);
            }

            for (int i = 0; i < staleBlockingGameplayWindowIds.Count; i++)
            {
                blockingGameplayWindows.Remove(
                    staleBlockingGameplayWindowIds[i]);
            }

            return staleBlockingGameplayWindowIds.Count > 0;
        }

        private void ScheduleNextAutoInterstitial(float delaySeconds = -1f)
        {
            if (!autoInterstitialEnabled || !normalGameplayStarted)
            {
                nextAutoInterstitialTime = float.PositiveInfinity;
                return;
            }

            float delay = delaySeconds >= 0f
                ? delaySeconds
                : GetAutoInterstitialInterval();
            nextAutoInterstitialTime = Time.unscaledTime + delay;
            nextAutoInterstitialCheckTime = 0f;
            lastAutoInterstitialBlockReason = null;
            Debug.Log($"[GamePush Ads] Timer fullscreen scheduled in {delay:F1}s.");
        }

        private float GetAutoInterstitialInterval()
        {
#if UNITY_EDITOR
            if (useEditorInterstitialInterval)
            {
                return editorInterstitialInterval;
            }
#endif

            if (TryGetGamePushInterstitialInterval(out float interval))
                return interval;

            return Mathf.Max(
                MinimumInterstitialInterval,
                autoInterstitialInterval);
        }

        private float GetRewardedInterstitialCooldown()
        {
#if UNITY_EDITOR
            if (useEditorInterstitialInterval)
                return editorInterstitialInterval;
#endif

            if (TryGetGamePushInterstitialInterval(out float interval))
                return interval;

            return Mathf.Max(
                MinimumInterstitialInterval,
                rewardedInterstitialCooldown);
        }

        private bool TryGetGamePushInterstitialInterval(out float interval)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (IsReady && GP_Variables.Has(InterstitialIntervalVariableKey))
            {
                int configuredSeconds = GP_Variables.GetInt(InterstitialIntervalVariableKey);
                if (configuredSeconds > 0)
                {
                    interval = configuredSeconds;
                    return true;
                }
            }
#endif

            interval = 0f;
            return false;
        }

        private bool CanShowFullscreenNow()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return Time.unscaledTime >= firstFullscreenAllowedTime
                && AreFullscreenAdsAvailable()
                && !fullscreenRequestInProgress
                && !IsAnyAdPlaying();
#else
            return false;
#endif
        }

        private bool BeginFullscreenRequest(bool showCountdownOverlay = false)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (fullscreenRequestInProgress)
                return false;

            fullscreenRequestInProgress = true;
            GP_Ads.ShowFullscreen(
                onFullscreenClose: HandleInterstitialClose,
                showCountdownOverlay: showCountdownOverlay);
            SimulateEditorInterstitial();
            return true;
#else
            return false;
#endif
        }

        private bool IsAnyAdPlaying()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return GP_Ads.IsFullscreenPlaying()
                || GP_Ads.IsPreloaderPlaying()
                || GP_Ads.IsRewardPlaying();
#else
            return false;
#endif
        }

        private bool CanUseCloudSave()
        {
#if UNITY_EDITOR
            if (LocalPlaytestSaveMode.IgnoreCloudSaves)
                return false;
#endif

            return IsReady && cloudSaveEnabled && !string.IsNullOrWhiteSpace(cloudSaveFieldKey);
        }

#if UNITY_WEBGL || UNITY_EDITOR
        private static Order ParseOrder(string value)
        {
            return Enum.TryParse(value, true, out Order order) ? order : Order.DESC;
        }

        private static WithMe ParseWithMe(string value)
        {
            return Enum.TryParse(value, true, out WithMe withMe) ? withMe : WithMe.none;
        }
#endif

        private bool ShouldManagePause()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return manageGamePause && !ProjectData.AUTO_PAUSE_ON_ADS;
#else
            return false;
#endif
        }

        private void RefreshGamePause()
        {
            if (platformPaused || applicationPaused || !applicationHasFocus
                || activeAdvertisementCount > 0)
                PauseGame();
            else
                ResumeGame();
        }

        private void PauseGame()
        {
            if (!ShouldManagePause() || pausedByService) return;

            pausedByService = true;
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;

            Time.timeScale = 0f;

            if (pauseAudio)
            {
                AudioListener.pause = true;
            }
        }

        private void ResumeGame()
        {
            if (!ShouldManagePause() || !pausedByService) return;

            pausedByService = false;
            Time.timeScale = previousTimeScale;

            if (pauseAudio)
            {
                AudioListener.pause = previousAudioPause;
            }
        }

        private void SimulateEditorInterstitial()
        {
#if UNITY_EDITOR
            if (!simulateEditorAdPause) return;

            StopCoroutine(nameof(SimulateEditorInterstitialRoutine));
            StartCoroutine(SimulateEditorInterstitialRoutine());
#endif
        }

#if UNITY_EDITOR
        private IEnumerator SimulateEditorInterstitialRoutine()
        {
            HandleAdvertisementStart();
            yield return new WaitForSecondsRealtime(editorSimulatedAdDuration);
            HandleAdClose(success: true);
            HandleInterstitialClose(success: true);
        }

        [ContextMenu("GamePush/Log State")]
        private void LogEditorState()
        {
            Debug.Log(
                $"GamePushService: ready={IsReady}, platform={GetPlatformType()}, " +
                $"fullscreen={CanShowFullscreenNow()}, timerInterstitial={CanShowTimerInterstitial()}, " +
                $"countdown={IsCountdownOverlayEnabled()}, " +
                $"paused={IsPausedByGamePush}");
        }

        [ContextMenu("GamePush/Test Timer Interstitial")]
        private void TestTimerInterstitial()
        {
            Debug.Log($"GamePushService: timer interstitial started={TryShowTimerInterstitial()}");
        }

        [ContextMenu("GamePush/Test Rewarded COINS")]
        private void TestRewardedCoins()
        {
            var started = TryShowRewarded(
                "COINS",
                rewardTag => Debug.Log($"GamePushService: rewarded reward={rewardTag}"),
                success => Debug.Log($"GamePushService: rewarded closed success={success}"));

            Debug.Log($"GamePushService: rewarded started={started}");
        }

        [ContextMenu("GamePush/Test Leaderboard")]
        private void TestLeaderboard()
        {
            OpenLeaderboard();
            Debug.Log("GamePushService: leaderboard open requested");
        }

        [ContextMenu("GamePush/Test Achievements Overlay")]
        private void TestAchievementsOverlay()
        {
            OpenAchievements(
                () => Debug.Log("GamePushService: achievements opened"),
                () => Debug.Log("GamePushService: achievements closed"));

            Debug.Log("GamePushService: achievements open requested");
        }

        [ContextMenu("GamePush/Test Main Chat")]
        private void TestMainChat()
        {
            OpenMainChat(
                () => Debug.Log("GamePushService: main chat opened"),
                () => Debug.Log("GamePushService: main chat closed"),
                () => Debug.LogWarning("GamePushService: main chat open error"));

            Debug.Log("GamePushService: main chat open requested");
        }

        [ContextMenu("GamePush/Test Achievement Unlock")]
        private void TestAchievementUnlock()
        {
            const string testAchievementTag = "TEST_ACHIEVEMENT";

            UnlockAchievement(
                testAchievementTag,
                idOrTag => Debug.Log($"GamePushService: achievement unlocked={idOrTag}"),
                error => Debug.LogWarning($"GamePushService: achievement unlock error={error}"));
        }

        [ContextMenu("GamePush/Log Cloud Save")]
        private void LogCloudSave()
        {
            bool hasSave = TryGetCloudSaveJson(out string json);
            Debug.Log($"GamePushService: cloudSave hasSave={hasSave}, length={(json != null ? json.Length : 0)}");
        }

        [ContextMenu("GamePush/Clear Cloud Save Field")]
        private void ClearCloudSaveField()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!CanUseCloudSave()) return;

            GP_Player.Set(cloudSaveFieldKey, string.Empty);
            GP_Player.Sync(SyncStorageType.cloud, true);
            Debug.Log("GamePushService: cloud save field cleared");
#endif
        }
#endif
    }
}
