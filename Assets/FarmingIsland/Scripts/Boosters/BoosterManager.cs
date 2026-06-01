using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class BoosterManager : MonoBehaviour
    {
        public static BoosterManager Instance { get; private set; }

        private readonly List<ActiveBoosterData> activeBoosters = new List<ActiveBoosterData>();
        private int lastReportedSecond = -1;
        private bool initialized;

        public event Action OnBoostersChanged;

        public IReadOnlyList<ActiveBoosterData> ActiveBoosters => activeBoosters;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            if (IslandManager.Instance == null)
            {
                Debug.LogWarning("BoosterManager requires IslandManager in the scene.");
                return;
            }

            activeBoosters.Clear();
            List<ActiveBoosterData> savedBoosters = IslandManager.Instance.LoadActiveBoosters();
            if (savedBoosters != null)
            {
                for (int i = 0; i < savedBoosters.Count; i++)
                {
                    ActiveBoosterData booster = savedBoosters[i];
                    if (booster != null && booster.RemainingSeconds > 0f && booster.Multiplier > 1f)
                        activeBoosters.Add(booster);
                }
            }

            IslandManager.Instance.OnSaveGame += SaveBoosters;
            initialized = true;
            OnBoostersChanged?.Invoke();
        }

        private void Update()
        {
            if (!initialized || activeBoosters.Count == 0) return;

            float deltaTime = Time.unscaledDeltaTime;
            bool removedExpired = false;

            for (int i = activeBoosters.Count - 1; i >= 0; i--)
            {
                activeBoosters[i].RemainingSeconds -= deltaTime;

                if (activeBoosters[i].RemainingSeconds <= 0f)
                {
                    activeBoosters.RemoveAt(i);
                    removedExpired = true;
                }
            }

            int currentSecond = Mathf.FloorToInt(Time.unscaledTime);
            if (removedExpired || currentSecond != lastReportedSecond)
            {
                lastReportedSecond = currentSecond;
                OnBoostersChanged?.Invoke();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnSaveGame -= SaveBoosters;
        }

        public void ActivateBooster(BoosterType type, float durationSeconds, float multiplier)
        {
            if (durationSeconds <= 0f || multiplier <= 1f) return;

            ActiveBoosterData existingBooster = FindBooster(type);
            if (existingBooster != null)
            {
                existingBooster.RemainingSeconds += durationSeconds;
                existingBooster.Multiplier = Mathf.Max(existingBooster.Multiplier, multiplier);
            }
            else
            {
                activeBoosters.Add(new ActiveBoosterData(type, durationSeconds, multiplier));
            }

            OnBoostersChanged?.Invoke();
        }

        public bool IsActive(BoosterType type)
        {
            return FindBooster(type) != null;
        }

        public float GetMultiplier(BoosterType type)
        {
            ActiveBoosterData booster = FindBooster(type);
            return booster != null ? booster.Multiplier : 1f;
        }

        public float GetRemainingSeconds(BoosterType type)
        {
            ActiveBoosterData booster = FindBooster(type);
            return booster != null ? booster.RemainingSeconds : 0f;
        }

        public int ApplyOrderRewardMultiplier(int reward)
        {
            return Mathf.RoundToInt(reward * GetMultiplier(BoosterType.OrderIncome));
        }

        public float ApplyCropGrowthDuration(float duration)
        {
            return duration / GetMultiplier(BoosterType.CropGrowth);
        }

        public float ApplyPlayerSpeedMultiplier(float speed)
        {
            return speed * GetMultiplier(BoosterType.PlayerSpeed);
        }

        private ActiveBoosterData FindBooster(BoosterType type)
        {
            for (int i = 0; i < activeBoosters.Count; i++)
            {
                ActiveBoosterData booster = activeBoosters[i];
                if (booster != null && booster.Type == type && booster.RemainingSeconds > 0f)
                    return booster;
            }

            return null;
        }

        private void SaveBoosters(GameData gameData)
        {
            if (gameData == null) return;

            gameData.ActiveBoosters = new List<ActiveBoosterData>();
            for (int i = 0; i < activeBoosters.Count; i++)
            {
                ActiveBoosterData booster = activeBoosters[i];
                if (booster != null && booster.RemainingSeconds > 0f && booster.Multiplier > 1f)
                    gameData.ActiveBoosters.Add(booster);
            }
        }
    }
}
