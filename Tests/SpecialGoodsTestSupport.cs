// Headless boundaries only. No game code or Unity assets use these types.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public class ScriptableObject { }
    public class Sprite { }
    public sealed class SerializeField : Attribute { }
    public sealed class TextAreaAttribute : Attribute { }
    public sealed class MinAttribute : Attribute { public MinAttribute(float value) { } }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string value) { } }
    public sealed class CreateAssetMenuAttribute : Attribute { public string fileName; public string menuName; }
    public static class Resources
    {
        public static readonly Dictionary<string, object> Values = new Dictionary<string, object>();
        public static T Load<T>(string path) where T : class
        { object value; return Values.TryGetValue(path, out value) ? value as T : null; }
    }
    public static class Mathf
    {
        public static int Max(int a, int b) { return Math.Max(a, b); }
        public static float Max(float a, float b) { return Math.Max(a, b); }
        public static int Clamp(int value, int min, int max) { return Math.Min(max, Math.Max(min, value)); }
        public static float Clamp01(float value) { return Math.Min(1f, Math.Max(0f, value)); }
        public static int RoundToInt(float value) { return (int)Math.Round(value); }
    }
}

namespace CryingSnow.FarmingIsland
{
    public enum GameLanguage { Russian, English }
    public static class LocalizationManager
    {
        public static GameLanguage CurrentLanguage;
        public static string Tr(string key, string fallback) { return fallback; }
    }
    public class ItemData
    {
        public string ItemId;
        public string DisplayName { get { return ItemId; } }
        public UnityEngine.Sprite Icon;
    }
    public sealed class Inventory : IDisposable
    {
        private readonly bool player;
        public bool AcceptItems = true;
        public int MaxSlots;
        public int ItemCount;
        public Inventory(bool isPlayer)
        {
            player = isPlayer;
            RefreshCapacity();
            SpecialGoodsProgression.Changed += RefreshCapacity;
        }
        private void RefreshCapacity() { MaxSlots = player ? ToolProgression.GetStats(ToolType.Inventory).SafeInventorySlots : 0; }
        public bool CompareTag(string tag) { return player && tag == "Player"; }
        public bool CanAddItem(string itemId, int amount) { return AcceptItems; }
        public bool TryAddRewardItem(string itemId, int amount) { if (!AcceptItems) return false; ItemCount += amount; return true; }
        public int CountItem(string itemId) { return ItemCount; }
        public void SubtractItem(string itemId, int amount) { ItemCount -= amount; }
        public void Dispose() { SpecialGoodsProgression.Changed -= RefreshCapacity; }
    }
    public sealed class IslandManager
    {
        public static IslandManager Instance;
        public MonetizationProgressData Progress = new MonetizationProgressData();
        private readonly ToolProgressData tools = new ToolProgressData();
        public readonly Dictionary<string, int> Wallet = new Dictionary<string, int>();
        public int Diamonds;
        public int Coin;
        public int SaveCount;
        public Action DiamondDebited;
        public bool IsGameDataLoaded { get { return Progress != null; } }
        public MonetizationProgressData LoadMonetizationProgressData() { Progress.EnsureDefaults(); return Progress; }
        public ToolProgressData LoadToolProgressData() { return tools; }
        public int GetCoreResourceAmount(string id) { int amount; return Wallet.TryGetValue(id, out amount) ? amount : 0; }
        public bool AddCoreResource(string id, int amount) { Wallet[id] = checked(GetCoreResourceAmount(id) + amount); return true; }
        public bool SpendDiamonds(int amount)
        { if (amount <= 0 || Diamonds < amount) return false; Diamonds -= amount; DiamondDebited?.Invoke(); return true; }
        public void AddDiamonds(int amount) { Diamonds += amount; }
        public void SaveGameNow() { SaveCount++; }
    }
    public class GamePushService
    {
        public readonly HashSet<string> Owned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public bool HasVerifiedPermanentPurchase(string tag) { return Owned.Contains(tag); }
    }
    public enum AudioID { Cash, UI_Decline }
    public class AudioManager { public static AudioManager Instance; public void PlaySFX(AudioID id) { } }
    public class UIManager
    {
        public static UIManager Instance;
        public void ShowNotEnoughCoinsMessage() { }
        public void ShowNotEnoughResourcesMessage() { }
    }
    public static class UpgradeCostUtility
    {
        public static int GetToolUpgradeCoinCost(ToolType type, ToolLevelData level) { return level.CoinCost; }
        public static int GetToolUpgradeItemCost(ToolType type, ToolUpgradeItemCost cost) { return cost.Amount; }
    }
}
