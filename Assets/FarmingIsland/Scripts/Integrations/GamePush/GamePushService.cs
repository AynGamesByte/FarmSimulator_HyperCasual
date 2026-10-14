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
        public bool IsBackendAllowed { get; private set; }
        private bool platformChatAvailable;
        public bool IsPausedByGamePush => pausedByService;
        public bool IsGameplayPaused => pausedByService || platformPaused
            || applicationPaused || !applicationHasFocus
            || activeAdvertisementCount > 0
            || (SaveManager.Instance != null && !SaveManager.Instance.CanPlay);
        internal bool HasBlockingGameplayUi => blockingGameplayWindows.Count > 0;
        public bool IsPaymentCatalogReady { get; private set; }
        public bool IsPurchaseInProgress { get; private set; }
        internal bool IsSavingConsumableProgress { get; private set; }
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

#if UNITY_EDITOR
        [Header("Editor Debug")]
        [SerializeField] private bool emulateBackendAllowedInEditor = true;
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
        private Action<bool> receiptsFetched;
        private bool paymentFetchInProgress;
        private int paymentFetchPlayerId;
        private Coroutine receiptFetchTimeout;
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
        private readonly List<FetchProducts> paymentProducts =
            new List<FetchProducts>();
        private readonly List<FetchPlayerPurchases> playerPurchases =
            new List<FetchPlayerPurchases>();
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
            return BeginConsumableTransaction(productTag, beginDelivery, onCompleted, allowCheckout: true);
        }

        public bool TryResumeConsumablePurchase(
            string productTag,
            Func<Action<bool>, bool> beginDelivery,
            Action<bool> onCompleted = null)
        {
            return BeginConsumableTransaction(productTag, beginDelivery, onCompleted, allowCheckout: false);
        }

        private bool BeginConsumableTransaction(
            string productTag,
            Func<Action<bool>, bool> beginDelivery,
            Action<bool> onCompleted,
            bool allowCheckout)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            SaveManager saves = SaveManager.Instance;
            if (saves == null || !saves.CanPlay || saves.IsSyncing) return false;
            GameData purchaseData = saves.Data;
            bool SameProfile() => ReferenceEquals(saves.Data, purchaseData) && saves.IsProfileCurrent(saves.PlayerId);
            if (string.IsNullOrWhiteSpace(productTag)
                || beginDelivery == null
                || !ArePaymentsAvailable()
                || IsPurchaseInProgress
                || (allowCheckout && !TryGetPaymentProduct(productTag, out _)))
                return false;

            IsPurchaseInProgress = true;
            PaymentsChanged?.Invoke();
            string receiptKey = string.Empty;
            bool completed = false;
            bool deliveryStarted = false;
            bool consumptionStarted = false;
            void Complete(bool success)
            {
                if (completed) return;
                completed = true;
                CompletePurchase(success && SameProfile(), onCompleted);
            }

            void ConsumeAfterDelivery(bool deliverySaved)
            {
                if (completed) return;
                IsSavingConsumableProgress = false;
                if (!deliverySaved || !SameProfile()) { Complete(false); return; }
                if (consumptionStarted) return;
                consumptionStarted = true;
                GP_Payments.Consume(productTag, _ =>
                {
                    if (!SameProfile()) { Complete(false); return; }
                    // The transaction stays locked through the acknowledged journal cleanup.
                    RemoveConsumedPurchase(productTag);
                    IsSavingConsumableProgress = true;
                    SpecialGoodsPurchaseRecovery.CompleteConsumedPurchase(
                        productTag, receiptKey, cleaned =>
                        {
                            if (!cleaned)
                                Debug.LogWarning($"[GamePush IAP] Reward saved and {productTag} consumed; journal cleanup was not acknowledged. Next checkout still requires a clean boundary.");
                            Complete(true); // The paid goods were saved before Consume, even if cleanup failed.
                        });
                }, () => Complete(false));
            }

            void Deliver()
            {
                if (completed || deliveryStarted) return;
                if (!SameProfile()) { Complete(false); return; }
                deliveryStarted = true;
                IsSavingConsumableProgress = true;
                try
                {
                    if (!beginDelivery(ConsumeAfterDelivery)) Complete(false);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    Complete(false);
                }
            }

            void ReadPaidReceipt(bool fetched)
            {
                if (completed) return;
                if (!fetched || !SameProfile()) { Complete(false); return; }
                receiptKey = GetPurchaseReceiptKey(productTag);
                if (string.IsNullOrEmpty(receiptKey))
                {
                    Debug.LogWarning($"[GamePush IAP] Cannot identify a single outstanding receipt for {productTag}; no grant or Consume.");
                    Complete(false);
                    return;
                }
                Deliver();
            }

            void Checkout()
            {
                IsSavingConsumableProgress = false;
                SetPaymentOverlayActive(true);
                GP_Payments.Purchase(productTag, _ =>
                {
                    SetPaymentOverlayActive(false);
#if UNITY_EDITOR
                    // The installed Editor emulator does not create a receipt on Purchase.
                    Deliver();
#else
                    FetchPurchaseReceipts(ReadPaidReceipt);
#endif
                }, () => Complete(false));
            }

            // Fresh absence of a receipt plus an acknowledged empty journal forms
            // the boundary between two purchases, even if their fingerprints match.
            FetchPurchaseReceipts(fetched =>
            {
                if (completed) return;
                if (!fetched || !SameProfile()) { Complete(false); return; }
                int count = GetUnconsumedPurchaseCount(productTag);
                if (count > 1)
                {
                    Debug.LogWarning($"[GamePush IAP] Multiple outstanding receipts for {productTag}; tag-based Consume is ambiguous.");
                    Complete(false);
                    return;
                }
                if (count == 1) { ReadPaidReceipt(true); return; }
                IsSavingConsumableProgress = true;
                SpecialGoodsPurchaseRecovery.CompleteConsumedPurchase(productTag, null, cleaned =>
                {
                    if (completed) return;
                    if (!cleaned || !SameProfile()) { Complete(false); return; }
                    if (allowCheckout) Checkout();
                    else Complete(true); // Recovery never starts a new paid checkout.
                });
            });
            return true;
#else
            return false;
#endif
        }

        public string GetPurchaseReceiptKey(string productTag)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            // This is a fingerprint of available SDK fields, NOT a guaranteed transaction ID.
            // Keep its format for existing journals; never select the first of several receipts.
            if (GetUnconsumedPurchaseCount(productTag) != 1) return string.Empty;
            int productId = GetPaymentProductId(productTag);
            for (int i = 0; i < playerPurchases.Count; i++)
            {
                FetchPlayerPurchases receipt = playerPurchases[i];
                if (!PurchaseMatches(receipt, productTag, productId)) continue;
                string identity = receipt.productId + "|" + receipt.tag + "|"
                    + receipt.createdAt + "|" + receipt.payload;
                using (var sha = System.Security.Cryptography.SHA256.Create())
                    return Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(identity)));
            }
#endif
            return string.Empty;
        }

        internal int GetUnconsumedPurchaseCount(string productTag)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            int count = 0;
            int productId = GetPaymentProductId(productTag);
            for (int i = 0; i < playerPurchases.Count; i++)
                if (PurchaseMatches(playerPurchases[i], productTag, productId)) count++;
            return count;
#else
            return 0;
#endif
        }

#if UNITY_WEBGL || UNITY_EDITOR
        private void FetchPurchaseReceipts(Action<bool> completed)
        {
            receiptsFetched = completed;
            RefreshPayments();
        }

        private IEnumerator WaitForPurchaseReceipt()
        {
            yield return new WaitForSecondsRealtime(20f);
            receiptFetchTimeout = null;
            HandlePaymentProductsError(); // Release the fetch lock and retry; never consume an unknown receipt.
        }
#endif

        public void RefreshPayments()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady || paymentFetchInProgress
                || (IsPurchaseInProgress && receiptsFetched == null)) return;
            paymentFetchInProgress = true;
            paymentFetchPlayerId = GP_Player.GetID();
            playerPurchasesReady = false;
            if (receiptFetchTimeout != null) StopCoroutine(receiptFetchTimeout);
            receiptFetchTimeout = StartCoroutine(WaitForPurchaseReceipt());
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
            SaveManager saves = SaveManager.Instance;
            if (saves == null || !saves.CanPlay || saves.IsSyncing) return false;
            GameData purchaseData = saves.Data;
            bool SameProfile() => ReferenceEquals(saves.Data, purchaseData) && saves.IsProfileCurrent(saves.PlayerId);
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

                success = success && SameProfile();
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
                receiptsFetched = null;
                if (receiptFetchTimeout != null)
                {
                    StopCoroutine(receiptFetchTimeout);
                    receiptFetchTimeout = null;
                }
                IsSavingConsumableProgress = false;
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
            if (!IsReady || !IsBackendAllowed) return;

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
            if (!IsReady || !IsBackendAllowed) return;

            GP_Achievements.Open(onOpen, onClose);
#endif
        }

        public bool IsMainChatEnabled()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return IsReady && IsBackendAllowed && platformChatAvailable && GP_Channels.IsMainChatEnabled();
#else
            return false;
#endif
        }

        public void OpenMainChat(Action onOpen = null, Action onClose = null, Action onOpenError = null)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady || !IsBackendAllowed || !platformChatAvailable)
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
            if (!IsReady || !IsBackendAllowed || string.IsNullOrWhiteSpace(idOrTag)) return;

            GP_Achievements.Unlock(idOrTag, onUnlock, onError);
#endif
        }

        public void SetAchievementProgress(string idOrTag, int progress, Action<string> onProgress = null, Action onError = null)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady || !IsBackendAllowed || string.IsNullOrWhiteSpace(idOrTag)) return;

            GP_Achievements.SetProgress(idOrTag, progress, onProgress, onError);
#endif
        }

        public bool HasAchievement(string idOrTag)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return IsReady && IsBackendAllowed && !string.IsNullOrWhiteSpace(idOrTag) && GP_Achievements.Has(idOrTag);
#else
            return false;
#endif
        }

        public int GetAchievementProgress(string idOrTag)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return IsReady && IsBackendAllowed && !string.IsNullOrWhiteSpace(idOrTag) ? GP_Achievements.GetProgress(idOrTag) : 0;
#else
            return 0;
#endif
        }

        public void AddScore(int score)
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!IsReady) return;

            GP_Player.AddScore(score);
#endif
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

        private void ReadPlatformCapabilities()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // GamePush Unity plugin 1.8.1 exposes these properties through its custom-value API.
            IsBackendAllowed = bool.TryParse(GP_Custom.Value("gp.platform.isBackendAllowed"), out bool allowed) && allowed;
            platformChatAvailable = bool.TryParse(GP_Custom.Value("gp.platform.isChatAvailable"), out bool chatAllowed) && chatAllowed;
#elif UNITY_EDITOR
            IsBackendAllowed = emulateBackendAllowedInEditor;
            platformChatAvailable = true;
#else
            IsBackendAllowed = false;
            platformChatAvailable = false;
#endif
            Debug.Log($"[GamePush] Platform capabilities: backendAllowed={IsBackendAllowed}, chatAvailable={platformChatAvailable}.");
        }

        private void HandleReady()
        {
            if (IsReady) return;

            IsReady = true;
            ReadPlatformCapabilities();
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
            // Wait for SDK progress, gameplay restoration and the first rendered UI frame.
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

                SaveManager.Instance?.NotifyGameplayReady();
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
            // Only one outstanding receipt was allowed into this transaction.
            // Do not silently discard additional payments from the cache.
            int productId = GetPaymentProductId(productTag);
            for (int i = playerPurchases.Count - 1; i >= 0; i--)
            {
                if (PurchaseMatches(playerPurchases[i], productTag, productId))
                {
                    playerPurchases.RemoveAt(i);
                    break;
                }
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
            paymentFetchInProgress = false;
            Action<bool> failed = receiptsFetched;
            receiptsFetched = null;
            if (receiptFetchTimeout != null)
            {
                StopCoroutine(receiptFetchTimeout);
                receiptFetchTimeout = null;
            }
            failed?.Invoke(false);
            ScheduleConsumablePurchaseRecovery();
            IsPaymentCatalogReady = true;
            RestoreKnownPurchases();
            PaymentsChanged?.Invoke();
        }

        private void HandlePlayerPurchases(
            List<FetchPlayerPurchases> purchases)
        {
            bool previousProfile = paymentFetchInProgress && paymentFetchPlayerId != GP_Player.GetID();
            paymentFetchInProgress = false;
            if (previousProfile)
            {
                Action<bool> cancelled = receiptsFetched;
                receiptsFetched = null;
                cancelled?.Invoke(false);
                RefreshPayments();
                return;
            }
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
            Action<bool> fetched = receiptsFetched;
            receiptsFetched = null;
            if (receiptFetchTimeout != null)
            {
                StopCoroutine(receiptFetchTimeout);
                receiptFetchTimeout = null;
            }
            fetched?.Invoke(true);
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
            // StartCoroutine runs to the first yield before assigning its handle.
            // Never finish synchronously and leave a completed handle blocking future recovery.
            yield return null;
            while (IsReady)
            {
                if (!playerPurchasesReady && !paymentFetchInProgress && !IsPurchaseInProgress)
                {
                    yield return new WaitForSecondsRealtime(10f);
                    if (IsReady && !playerPurchasesReady && !paymentFetchInProgress && !IsPurchaseInProgress)
                        RefreshPayments();
                    continue;
                }

                SaveManager saves = SaveManager.Instance;
                IslandManager manager = IslandManager.Instance;
                PlayerController player =
                    FindFirstObjectByType<PlayerController>();
                Inventory inventory = player != null
                    ? player.Inventory
                    : null;

                if (manager != null
                    && manager.IsGameDataLoaded
                    && saves != null && saves.CanPlay && !saves.IsSyncing
                    && !IsPurchaseInProgress
                    && playerPurchasesReady
                    && inventory != null
                    && inventory.IsInitialized)
                {
                    SpecialGoodsPurchaseRecovery
                        .RestoreConsumablePurchases(this, inventory);
                    if (!IsPurchaseInProgress && playerPurchasesReady
                        && !SpecialGoodsPurchaseRecovery.HasUnconsumedConsumables(this))
                        break;
                }

                yield return new WaitForSecondsRealtime(0.25f);
            }
            consumableRecoveryCoroutine = null;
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
                && (SaveManager.Instance == null || SaveManager.Instance.CanPlay)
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

        internal void RefreshSaveState()
        {
            RefreshGamePause();
            RefreshGameplayLifecycle();
        }

        internal void RetryPurchaseRecoveryAfterSave()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (IsPurchaseInProgress || !playerPurchasesReady) return;
            SpecialGoodsPurchaseRecovery.ResetRecoveryAttempts();
            ScheduleConsumablePurchaseRecovery();
#endif
        }

        internal void ResetPlayerPurchases()
        {
            confirmedPermanentPurchases.Clear();
            HasVerifiedAutoSellPurchase = false;
            SpecialGoodsPurchaseRecovery.ResetRecoveryAttempts();
#if UNITY_WEBGL || UNITY_EDITOR
            playerPurchases.Clear();
            playerPurchasesReady = false;
            RefreshPayments();
#endif
        }

        private bool ShouldManagePause()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            return (SaveManager.Instance != null && !SaveManager.Instance.CanPlay)
                || (manageGamePause && !ProjectData.AUTO_PAUSE_ON_ADS);
#else
            return false;
#endif
        }

        private void RefreshGamePause()
        {
            if (platformPaused || applicationPaused || !applicationHasFocus
                || activeAdvertisementCount > 0
                || (SaveManager.Instance != null && !SaveManager.Instance.CanPlay))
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
            if (!pausedByService) return;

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
            string json = GP_Init.isReady ? GP_Player.GetString(SaveManager.ProgressField) : string.Empty;
            bool hasSave = !string.IsNullOrWhiteSpace(json);
            Debug.Log($"GamePushService: cloudSave hasSave={hasSave}, length={(json != null ? json.Length : 0)}");
        }

#endif
    }
}
