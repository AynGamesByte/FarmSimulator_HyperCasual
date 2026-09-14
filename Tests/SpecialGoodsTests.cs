using System;
using System.Collections.Generic;
using System.Reflection;
using System.Web.Script.Serialization;
using CryingSnow.FarmingIsland;

// These tests compile the actual shop/catalog/progression/recovery sources.
// Unity rendering, SDK transport and the scene wallet are test doubles; this
// does not claim to be a browser payment test or a Unity Play Mode test.
internal static class SpecialGoodsTests
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
    }

    private static void Set(object target, string field, object value)
    {
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(target, value);
    }

    private static SpecialGoodsOffer Offer(string id, SpecialGoodsRewardType type,
        int amount = 1, int diamonds = 1, string tag = null)
    {
        var offer = new SpecialGoodsOffer();
        Set(offer, "offerId", id);
        Set(offer, "rewardType", type);
        Set(offer, "amount", amount);
        Set(offer, "diamondPurchaseEnabled", diamonds > 0);
        Set(offer, "diamondPrice", diamonds);
        Set(offer, "realMoneyPurchaseEnabled", tag != null);
        Set(offer, "gamePushProductTag", tag);
        return offer;
    }

    public static int Main()
    {
        var manager = new IslandManager { Diamonds = 1000 };
        IslandManager.Instance = manager;
        using (var player = new Inventory(true))
        using (var worker = new Inventory(false))
        {
            var small = Offer("resources_100", SpecialGoodsRewardType.CoreResourceBundle, 100, 15);
            var large = Offer("resources_400", SpecialGoodsRewardType.CoreResourceBundle, 400, 30);
            player.AcceptItems = false;
            Check(SpecialGoodsProgression.TryBuyWithDiamonds(small, player), "Full bag must accept wallet bundle.");
            Check(SpecialGoodsProgression.TryBuyWithDiamonds(small, player), "Resource pack must be repeatable.");
            Check(SpecialGoodsProgression.TryBuyWithDiamonds(large, player), "Large pack must be purchasable.");
            foreach (string id in CoreResourceCatalog.OrderedItemIds)
                Check(manager.GetCoreResourceAmount(id) == 600, "Each of FOUR resources must be granted: " + id);
            Check(manager.Diamonds == 940 && player.ItemCount == 0, "Wallet packs debit exact prices without inventory stacks.");
            Check(!SpecialGoodsProgression.IsOwned(small), "Repeatable cards must not become purchased.");

            manager.Diamonds = 14;
            Check(!SpecialGoodsProgression.TryBuyWithDiamonds(small, player)
                && manager.Diamonds == 14 && manager.GetCoreResourceAmount("Wood") == 600,
                "Insufficient diamonds must change neither wallet nor balance.");
            manager.Diamonds = 1000;
            manager.Wallet["Brick"] = int.MaxValue - 99;
            Check(!SpecialGoodsProgression.TryBuyWithDiamonds(small, player)
                && manager.GetCoreResourceAmount("Wood") == 600 && manager.Diamonds == 1000,
                "Validate the entire bundle before granting any resource or charging.");
            manager.Wallet["Brick"] = 600;

            var backpack = Offer("backpack_slots_10", SpecialGoodsRewardType.BackpackSlots, 10, 50);
            Check(SpecialGoodsProgression.TryBuyWithDiamonds(backpack, player), "Backpack purchase 1.");
            Check(SpecialGoodsProgression.TryBuyWithDiamonds(backpack, player), "Backpack purchase 2.");
            Check(SpecialGoodsProgression.TryBuyWithDiamonds(backpack, player), "Backpack purchase 3.");
            Check(player.MaxSlots == 48 && manager.Diamonds == 850, "18 + 30 slots must exceed the old 45 cap.");
            Check(!SpecialGoodsProgression.IsOwned(backpack), "Backpack remains repeatable.");
            Check(!SpecialGoodsProgression.TryBuyWithDiamonds(backpack, worker)
                && manager.Diamonds == 850, "Backpack purchases must not upgrade worker inventories.");
            ToolStats upgraded = ToolStats.CreateDefault(ToolType.Inventory);
            upgraded.InventorySlots = 45;
            ToolStats effective = ToolProgression.ApplySpecialGoodsBonuses(ToolType.Inventory, upgraded);
            Check(effective.InventorySlots == 75 && upgraded.InventorySlots == 45,
                "Normal upgrade preview includes extra slots without mutating its source stats.");

            var rare = Offer("rare_tool_set", SpecialGoodsRewardType.RareToolSet, 1, 80);
            Check(SpecialGoodsProgression.TryBuyWithDiamonds(rare, player), "Rare tools purchase.");
            int afterRare = manager.Diamonds;
            Check(!SpecialGoodsProgression.TryBuyWithDiamonds(rare, player)
                && manager.Diamonds == afterRare, "Owned one-time goods must not be charged again.");
            Check(SpecialGoodsProgression.ToolStyle == SpecialGoodsToolStyle.Rare
                && SpecialGoodsProgression.HarvestSpeedMultiplier == 1f, "Rare set is visual only.");

            var speed = Offer("speed_potion", SpecialGoodsRewardType.SpeedPotion, 1, 0, "SPECIAL_SPEED_POTION");
            var premium = Offer("premium_tool_set", SpecialGoodsRewardType.PremiumToolSet, 1, 0, "SPECIAL_PREMIUM_TOOLS");
            Check(SpecialGoodsProgression.TryGrant(speed, null), "Permanent IAP restores before inventory exists.");
            Check(SpecialGoodsProgression.TryGrant(speed, null), "Duplicate restore is successful and idempotent.");
            Check(Math.Abs(SpecialGoodsProgression.MovementSpeedMultiplier - 1.15f) < 0.0001f,
                "Permanent speed applies once, not per callback.");
            Check(SpecialGoodsProgression.TryGrant(premium, null)
                && SpecialGoodsProgression.ToolStyle == SpecialGoodsToolStyle.Premium, "Premium appearance wins over rare.");
            Check(Math.Abs(ToolProgression.GetStats(ToolType.Axe).SafeSpeed - 1.1f) < 0.0001f,
                "Premium changes effective harvesting speed.");
            Check(ToolProgression.GetStats(ToolType.WateringCan).SafeSpeed == 1f,
                "Harvest bonus does not change unrelated tool stats.");

            var json = new JavaScriptSerializer();
            string saved = json.Serialize(manager.Progress);
            var replacement = new IslandManager { Progress = json.Deserialize<MonetizationProgressData>(saved) };
            IslandManager.Instance = replacement;
            Check(SpecialGoodsProgression.ExtraBackpackSlots == 30 && SpecialGoodsProgression.IsOwned(rare)
                && SpecialGoodsProgression.IsOwned(speed) && SpecialGoodsProgression.IsOwned(premium),
                "Serialized ownership and slots follow the new scene's save, not stale cached state.");
            replacement.Progress = json.Deserialize<MonetizationProgressData>("{\"AutoSellUnlocked\":true}");
            replacement.Progress.EnsureDefaults();
            Check(replacement.Progress.AutoSellUnlocked && SpecialGoodsProgression.ExtraBackpackSlots == 0
                && !SpecialGoodsProgression.IsOwned(premium), "Old saves keep AutoSell and default new fields safely.");

            var pack950 = Offer("resources_950", SpecialGoodsRewardType.CoreResourceBundle, 950, 0, "SPECIAL_RESOURCES_950");
            var catalog = new SpecialGoodsCatalog();
            Set(catalog, "offers", new List<SpecialGoodsOffer> { speed, premium, pack950 });
            UnityEngine.Resources.Values["Data/SpecialGoodsCatalog"] = catalog;
            var service = new GamePushService();
            service.Owned.Add(speed.GamePushProductTag);
            service.Owned.Add(premium.GamePushProductTag);
            service.Owned.Add(pack950.GamePushProductTag);
            SpecialGoodsPurchaseRecovery.RestorePermanentPurchases(service);
            SpecialGoodsPurchaseRecovery.RestorePermanentPurchases(service);
            Check(SpecialGoodsProgression.IsOwned(speed) && SpecialGoodsProgression.IsOwned(premium)
                && replacement.SaveCount == 1, "Platform restore works with closed shop and saves only new ownership.");
            Check(replacement.GetCoreResourceAmount("Wood") == 0, "Permanent recovery must NEVER replay consumables.");
            Check(SpecialGoodsProgression.TryGrant(pack950, null)
                && SpecialGoodsProgression.TryGrant(pack950, null)
                && replacement.GetCoreResourceAmount("Wood") == 1900, "950 resource IAP grant remains repeatable.");

            replacement.Diamonds = 100;
            bool reentrantSucceeded = false;
            replacement.DiamondDebited = () => reentrantSucceeded = SpecialGoodsProgression.TryBuyWithDiamonds(small, player);
            Check(SpecialGoodsProgression.TryBuyWithDiamonds(small, player) && !reentrantSucceeded
                && replacement.Diamonds == 85, "Reentrant diamond events must not initiate a second purchase.");

            var legacy = Offer("bee_kit", SpecialGoodsRewardType.Item, 1, 25, "SPECIAL_BEE_KIT");
            Set(legacy, "item", new ItemData { ItemId = "BeeKit" });
            Check(legacy.IsValid && !legacy.IsOneTimePurchase, "Existing item offers stay valid and repeatable.");
            Check(!SpecialGoodsProgression.TryBuyWithDiamonds(legacy, player) && replacement.Diamonds == 85,
                "Full bag rejects legacy item before debit.");
            player.AcceptItems = true;
            Check(SpecialGoodsProgression.TryBuyWithDiamonds(legacy, player)
                && SpecialGoodsProgression.TryBuyWithDiamonds(legacy, player)
                && player.ItemCount == 2, "Existing construction goods still grant inventory items repeatedly.");

            replacement.Progress.SpecialGoodsMoveSpeedBonus = float.NaN;
            replacement.Progress.SpecialGoodsHarvestSpeedBonus = float.PositiveInfinity;
            replacement.Progress.BonusBackpackSlots = -10;
            replacement.Progress.EnsureDefaults();
            Check(SpecialGoodsProgression.MovementSpeedMultiplier == 1f
                && SpecialGoodsProgression.HarvestSpeedMultiplier == 1f
                && SpecialGoodsProgression.ExtraBackpackSlots == 0, "Invalid legacy bonus values cannot poison movement/capacity.");
        }

        Console.WriteLine("PASS: " + checks + " special goods checks (actual progression/catalog/recovery code; headless doubles).");
        return 0;
    }
}
