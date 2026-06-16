using System;
using System.Collections.Generic;

namespace CryingSnow.FarmingIsland
{
    public static class LocalizationDefaults
    {
        private readonly struct Entry
        {
            public readonly string Key;
            public readonly string Russian;
            public readonly string English;

            public Entry(string key, string russian, string english)
            {
                Key = key;
                Russian = russian;
                English = english;
            }
        }

        private static readonly Entry[] Entries =
        {
            new Entry("ui.button.buy", "\u041a\u0443\u043f\u0438\u0442\u044c", "Buy"),
            new Entry("ui.button.owned", "\u041a\u0443\u043f\u043b\u0435\u043d\u043e", "Owned"),
            new Entry("ui.button.select", "\u0412\u044b\u0431\u0440\u0430\u0442\u044c", "Select"),
            new Entry("ui.button.selected", "\u0412\u044b\u0431\u0440\u0430\u043d\u043e", "Selected"),
            new Entry("ui.button.hire", "\u041d\u0430\u043d\u044f\u0442\u044c", "Hire"),
            new Entry("ui.button.upgrade", "\u0423\u043b\u0443\u0447\u0448\u0438\u0442\u044c", "Upgrade"),
            new Entry("ui.button.claim", "\u0417\u0430\u0431\u0440\u0430\u0442\u044c", "Claim"),
            new Entry("ui.button.done", "\u041f\u043e\u043b\u0443\u0447\u0435\u043d\u043e", "Done"),
            new Entry("ui.button.close", "\u0417\u0430\u043a\u0440\u044b\u0442\u044c", "Close"),
            new Entry("ui.button.open", "\u041e\u0442\u043a\u0440\u044b\u0442\u044c", "Open"),
            new Entry("ui.button.cancel", "\u041e\u0442\u043c\u0435\u043d\u0430", "Cancel"),
            new Entry("ui.button.sell", "\u041f\u0440\u043e\u0434\u0430\u0442\u044c", "Sell"),
            new Entry("ui.button.delete", "\u0423\u0434\u0430\u043b\u0438\u0442\u044c", "Delete"),
            new Entry("ui.label.max", "\u041c\u0410\u041a\u0421", "MAX"),
            new Entry("ui.label.ready", "\u0413\u043e\u0442\u043e\u0432\u043e", "Ready"),
            new Entry("ui.label.loading", "\u0417\u0430\u0433\u0440\u0443\u0437\u043a\u0430", "Loading"),
            new Entry("ui.inventory.title", "\u0418\u043d\u0432\u0435\u043d\u0442\u0430\u0440\u044c", "Inventory"),
            new Entry("ui.customization.title", "\u041a\u0430\u0441\u0442\u043e\u043c\u0438\u0437\u0430\u0446\u0438\u044f", "Customization"),
            new Entry("ui.settings.title", "\u041d\u0430\u0441\u0442\u0440\u043e\u0439\u043a\u0438", "Settings"),
            new Entry("ui.settings.sfx", "\u0417\u0432\u0443\u043a\u0438", "Sound Effects"),
            new Entry("ui.settings.bgm", "\u041c\u0443\u0437\u044b\u043a\u0430", "Background Music"),
            new Entry("ui.settings.vibration", "\u0412\u0438\u0431\u0440\u0430\u0446\u0438\u044f", "Vibration"),
            new Entry("ui.settings.shadows", "\u0422\u0435\u043d\u0438", "Shadows"),
            new Entry("ui.settings.resolution", "\u0420\u0430\u0437\u0440\u0435\u0448\u0435\u043d\u0438\u0435:", "Resolution:"),
            new Entry("ui.settings.render_scale", "\u041c\u0430\u0441\u0448\u0442\u0430\u0431 \u0440\u0435\u043d\u0434\u0435\u0440\u0430", "Render Scale"),
            new Entry("ui.shop.tools_title", "\u0418\u043d\u0441\u0442\u0440\u0443\u043c\u0435\u043d\u0442\u044b", "Tools"),
            new Entry("ui.shop.blueprints_title", "\u0427\u0435\u0440\u0442\u0435\u0436\u0438", "Blueprints"),
            new Entry("ui.shop.customization_title", "\u041e\u0434\u0435\u0436\u0434\u0430", "Clothes"),
            new Entry("ui.minimap.select_destination", "\u0412\u044b\u0431\u0435\u0440\u0438 \u043f\u0440\u0438\u0447\u0430\u043b \u043d\u0430\u0437\u043d\u0430\u0447\u0435\u043d\u0438\u044f...", "Select destination dock..."),
            new Entry("ui.minimap.you", "\u0422\u044b", "You"),
            new Entry("ui.merchant.buying_items", "\u042f \u043f\u043e\u043a\u0443\u043f\u0430\u044e \u044d\u0442\u0438 \u0442\u043e\u0432\u0430\u0440\u044b:", "I'm buying these items:"),
            new Entry("ui.status.unavailable", "\u041f\u043e\u043a\u0430 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u043e", "Unavailable"),
            new Entry("ui.status.can_claim", "\u041c\u043e\u0436\u043d\u043e \u0437\u0430\u0431\u0440\u0430\u0442\u044c", "Ready to claim"),
            new Entry("ui.status.claimed", "\u041f\u043e\u043b\u0443\u0447\u0435\u043d\u043e", "Claimed"),
            new Entry("ui.status.in_progress", "\u0412 \u043f\u0440\u043e\u0446\u0435\u0441\u0441\u0435", "In progress"),
            new Entry("ui.status.no_reward", "\u041d\u0435\u0442 \u043d\u0430\u0433\u0440\u0430\u0434\u044b", "No reward"),
            new Entry("ui.toast.inventory_full", "\u0418\u043d\u0432\u0435\u043d\u0442\u0430\u0440\u044c \u043f\u043e\u043b\u043e\u043d", "Inventory is full"),
            new Entry("ui.toast.not_enough_coins", "\u041c\u0430\u043b\u043e \u043c\u043e\u043d\u0435\u0442", "Not enough coins"),
            new Entry("ui.toast.not_enough_resources", "\u041d\u0435 \u0445\u0432\u0430\u0442\u0430\u0435\u0442 \u0440\u0435\u0441\u0443\u0440\u0441\u043e\u0432", "Not enough resources"),
            new Entry("ui.toast.rewarded_ad_unavailable", "\u0420\u0435\u043a\u043b\u0430\u043c\u0430 \u043f\u043e\u043a\u0430 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u0430", "Rewarded ad is not available"),
            new Entry("ui.toast.missing_blueprint", "\u041d\u0443\u0436\u0435\u043d \u0447\u0435\u0440\u0442\u0435\u0436", "Blueprint required"),
            new Entry("ui.toast.missing_tool_format", "\u041d\u0443\u0436\u0435\u043d \u0438\u043d\u0441\u0442\u0440\u0443\u043c\u0435\u043d\u0442: {0}", "Tool required: {0}"),
            new Entry("ui.experience.level_format", "\u0423\u0440\u043e\u0432\u0435\u043d\u044c {0}", "Level {0}"),
            new Entry("ui.experience.progress_format", "{0}/{1}", "{0}/{1}"),
            new Entry("ui.experience.gain_format", "+{0} \u043e\u043f\u044b\u0442\u0430", "+{0} XP"),
            new Entry("tool.axe", "\u0442\u043e\u043f\u043e\u0440", "axe"),
            new Entry("tool.pickaxe", "\u043a\u0438\u0440\u043a\u0430", "pickaxe"),
            new Entry("ui.order_board.title", "\u0414\u043e\u0441\u043a\u0430 \u0437\u0430\u043a\u0430\u0437\u043e\u0432", "Order Board"),
            new Entry("ui.order_board.next_orders_format", "\u041d\u043e\u0432\u044b\u0435 \u0437\u0430\u043a\u0430\u0437\u044b \u0447\u0435\u0440\u0435\u0437 {0}", "New orders in {0}"),
            new Entry("ui.daily_quests.title", "\u0415\u0436\u0435\u0434\u043d\u0435\u0432\u043d\u044b\u0435 \u0437\u0430\u0434\u0430\u043d\u0438\u044f", "Daily Quests"),
            new Entry("ui.daily_quests.hud_title", "> \u0415\u0416\u0415\u0414\u041d\u0415\u0412\u041d\u042b\u0415 \u0417\u0410\u0414\u0410\u041d\u0418\u042f", "> DAILY QUESTS"),
            new Entry("ui.daily_quests.unavailable", "\u0417\u0430\u0434\u0430\u043d\u0438\u044f \u043f\u043e\u043a\u0430 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u044b", "Quests are unavailable"),
            new Entry("ui.daily_quests.quest_unavailable", "\u0417\u0430\u0434\u0430\u043d\u0438\u0435 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u043e", "Quest unavailable"),
            new Entry("ui.daily_quests.default_title", "\u0415\u0436\u0435\u0434\u043d\u0435\u0432\u043d\u043e\u0435 \u0437\u0430\u0434\u0430\u043d\u0438\u0435", "Daily Quest"),
            new Entry("ui.daily_quests.completion_reward_prefix", "\u0411\u043e\u043d\u0443\u0441 \u0437\u0430 \u0432\u0441\u0435 \u0437\u0430\u0434\u0430\u043d\u0438\u044f: ", "All quests bonus: "),
            new Entry("ui.daily_quests.not_configured", "\u0417\u0430\u0434\u0430\u043d\u0438\u044f \u043d\u0435 \u043d\u0430\u0441\u0442\u0440\u043e\u0435\u043d\u044b", "Quests are not configured"),
            new Entry("ui.daily_quests.all_completed", "\u0412\u0441\u0435 \u0437\u0430\u0434\u0430\u043d\u0438\u044f \u0432\u044b\u043f\u043e\u043b\u043d\u0435\u043d\u044b", "All quests completed"),
            new Entry("ui.daily_quests.all_rewards_claimed", "\u0412\u0441\u0435 \u043d\u0430\u0433\u0440\u0430\u0434\u044b \u043d\u0430 \u0441\u0435\u0433\u043e\u0434\u043d\u044f \u043f\u043e\u043b\u0443\u0447\u0435\u043d\u044b", "All rewards claimed today"),
            new Entry("ui.daily_quests.hint", "\u0412\u044b\u043f\u043e\u043b\u043d\u0438 \u0437\u0430\u0434\u0430\u043d\u0438\u044f \u0438 \u0437\u0430\u0431\u0435\u0440\u0438 \u043d\u0430\u0433\u0440\u0430\u0434\u044b", "Complete quests and claim rewards"),
            new Entry("ui.daily_rewards.title", "\u0415\u0436\u0435\u0434\u043d\u0435\u0432\u043d\u0430\u044f \u043d\u0430\u0433\u0440\u0430\u0434\u0430", "Daily Reward"),
            new Entry("ui.daily_rewards.unavailable", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u043f\u043e\u043a\u0430 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u044b", "Rewards are unavailable"),
            new Entry("ui.daily_rewards.not_configured", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u043d\u0435 \u043d\u0430\u0441\u0442\u0440\u043e\u0435\u043d\u044b", "Rewards are not configured"),
            new Entry("ui.daily_rewards.loading", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u0437\u0430\u0433\u0440\u0443\u0436\u0430\u044e\u0442\u0441\u044f", "Rewards are loading"),
            new Entry("ui.daily_rewards.no_config", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u043d\u0435 \u043d\u0430\u0441\u0442\u0440\u043e\u0435\u043d\u044b", "No rewards configured"),
            new Entry("ui.daily_rewards.day", "\u0414\u0435\u043d\u044c", "Day"),
            new Entry("ui.daily_rewards.day_format", "\u0414\u0435\u043d\u044c {0}", "Day {0}"),
            new Entry("ui.daily_rewards.next_format", "\u0414\u043e \u0441\u043b\u0435\u0434\u0443\u044e\u0449\u0435\u0439 \u043d\u0430\u0433\u0440\u0430\u0434\u044b {0}", "Next reward in {0}"),
            new Entry("ui.playtime_rewards.title", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u0437\u0430 \u0432\u0440\u0435\u043c\u044f", "Playtime Rewards"),
            new Entry("ui.playtime_rewards.default_milestone", "\u041d\u0430\u0433\u0440\u0430\u0434\u0430 \u0437\u0430 \u0432\u0440\u0435\u043c\u044f", "Playtime Reward"),
            new Entry("ui.playtime_rewards.unavailable", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u043f\u043e\u043a\u0430 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u043d\u044b", "Rewards are unavailable"),
            new Entry("ui.playtime_rewards.all_claimed", "\u0412\u0441\u0435 \u043d\u0430\u0433\u0440\u0430\u0434\u044b \u043d\u0430 \u0441\u0435\u0433\u043e\u0434\u043d\u044f \u043f\u043e\u043b\u0443\u0447\u0435\u043d\u044b", "All rewards claimed today"),
            new Entry("ui.playtime_rewards.come_back_tomorrow", "\u0412\u043e\u0437\u0432\u0440\u0430\u0449\u0430\u0439\u0441\u044f \u0437\u0430\u0432\u0442\u0440\u0430", "Come back tomorrow"),
            new Entry("ui.playtime_rewards.not_configured", "\u041d\u0430\u0433\u0440\u0430\u0434\u044b \u043d\u0435 \u043d\u0430\u0441\u0442\u0440\u043e\u0435\u043d\u044b", "Rewards are not configured"),
            new Entry("ui.playtime_rewards.next_format", "\u041e\u0441\u0442\u0430\u043b\u043e\u0441\u044c {0}", "{0} left"),
            new Entry("ui.rewards_hub.title_format", "\u041d\u0410\u0413\u0420\u0410\u0414\u042b - {0}", "REWARDS - {0}"),
            new Entry("ui.rewards_hub.tab_playtime", "\u0412\u0420\u0415\u041c\u042f", "PLAYTIME"),
            new Entry("ui.rewards_hub.tab_daily", "\u0414\u0415\u041d\u042c", "DAILY"),
            new Entry("ui.rewards_hub.tab_quests", "\u0417\u0410\u0414\u0410\u041d\u0418\u042f", "QUESTS"),
            new Entry("ui.silo.title_format", "\u0421\u0438\u043b\u043e\u0441 (\u0443\u0440. {0})", "Silo (Lv. {0})"),
            new Entry("ui.silo.capacity_format", "\u0412\u043c\u0435\u0441\u0442\u0438\u043c\u043e\u0441\u0442\u044c: {0} {1}", "Capacity: {0} {1}"),
            new Entry("ui.farmer.title_format", "\u0424\u0435\u0440\u043c\u0435\u0440 {0} (\u0443\u0440. {1})", "Farmer {0} (Lv. {1})"),
            new Entry("ui.farmer.no_farm", "\u0424\u0435\u0440\u043c\u0430 \u043d\u0435 \u043d\u0430\u0439\u0434\u0435\u043d\u0430", "No Farm Found"),
            new Entry("ui.farmer.no_farmer", "\u0424\u0435\u0440\u043c\u0435\u0440 \u043d\u0435 \u043d\u0430\u043d\u044f\u0442", "No Farmer Hired"),
            new Entry("ui.animal.title_format", "{0} (\u0443\u0440. {1})", "{0} (Lv. {1})"),
            new Entry("ui.animal.rate_format", "\u0421\u043a\u043e\u0440\u043e\u0441\u0442\u044c: {0:0.##}\u0441", "Rate: {0:0.##}s"),
            new Entry("animal.poultry", "\u041f\u0442\u0438\u0446\u044b", "Poultry"),
            new Entry("animal.dairy", "\u041c\u043e\u043b\u043e\u0447\u043d\u044b\u0435", "Dairy"),
            new Entry("animal.fiber", "\u0428\u0435\u0440\u0441\u0442\u044f\u043d\u044b\u0435", "Fiber"),
            new Entry("ui.build.missing_blueprint", "\u041d\u0443\u0436\u0435\u043d \u0447\u0435\u0440\u0442\u0435\u0436", "Blueprint required"),
            new Entry("ui.build.info_format", "{0}\nWood: {1}/{2}\nStone: {3}/{4}", "{0}\nWood: {1}/{2}\nStone: {3}/{4}"),
            new Entry("ui.silo.full", "\u0421\u0438\u043b\u043e\u0441 \u043f\u043e\u043b\u043e\u043d!", "The silo is full!"),
            new Entry("ui.item.generic", "\u041f\u0440\u0435\u0434\u043c\u0435\u0442", "Item"),
            new Entry("ui.resource.generic", "\u0420\u0435\u0441\u0443\u0440\u0441", "Resource"),
            new Entry("item.aloe", "\u0410\u043b\u043e\u044d", "Aloe"),
            new Entry("item.apple", "\u042f\u0431\u043b\u043e\u043a\u043e", "Apple"),
            new Entry("item.butterflyfish", "\u0420\u044b\u0431\u0430-\u0431\u0430\u0431\u043e\u0447\u043a\u0430", "Butterflyfish"),
            new Entry("item.cactus", "\u041a\u0430\u043a\u0442\u0443\u0441", "Cactus"),
            new Entry("item.carrot", "\u041c\u043e\u0440\u043a\u043e\u0432\u044c", "Carrot"),
            new Entry("item.catfish", "\u0421\u043e\u043c", "Catfish"),
            new Entry("item.clownfish", "\u0420\u044b\u0431\u0430-\u043a\u043b\u043e\u0443\u043d", "Clownfish"),
            new Entry("item.coconut", "\u041a\u043e\u043a\u043e\u0441", "Coconut"),
            new Entry("item.coin", "\u041c\u043e\u043d\u0435\u0442\u0430", "Coin"),
            new Entry("item.corn", "\u041a\u0443\u043a\u0443\u0440\u0443\u0437\u0430", "Corn"),
            new Entry("item.daikon", "\u0414\u0430\u0439\u043a\u043e\u043d", "Daikon"),
            new Entry("item.dates", "\u0424\u0438\u043d\u0438\u043a\u0438", "Dates"),
            new Entry("item.egg_chicken", "\u041a\u0443\u0440\u0438\u043d\u043e\u0435 \u044f\u0439\u0446\u043e", "Chicken Egg"),
            new Entry("item.egg_duck", "\u0423\u0442\u0438\u043d\u043e\u0435 \u044f\u0439\u0446\u043e", "Duck Egg"),
            new Entry("item.egg_ostrich", "\u0421\u0442\u0440\u0430\u0443\u0441\u0438\u043d\u043e\u0435 \u044f\u0439\u0446\u043e", "Ostrich Egg"),
            new Entry("item.eggplant", "\u0411\u0430\u043a\u043b\u0430\u0436\u0430\u043d", "Eggplant"),
            new Entry("item.fig", "\u0418\u043d\u0436\u0438\u0440", "Fig"),
            new Entry("item.goldfish", "\u0417\u043e\u043b\u043e\u0442\u0430\u044f \u0440\u044b\u0431\u043a\u0430", "Goldfish"),
            new Entry("item.green_apple", "\u0417\u0435\u043b\u0435\u043d\u043e\u0435 \u044f\u0431\u043b\u043e\u043a\u043e", "Green Apple"),
            new Entry("item.grouper", "\u0413\u0440\u0443\u043f\u0435\u0440", "Grouper"),
            new Entry("item.lemon", "\u041b\u0438\u043c\u043e\u043d", "Lemon"),
            new Entry("item.milk_camel", "\u0412\u0435\u0440\u0431\u043b\u044e\u0436\u044c\u0435 \u043c\u043e\u043b\u043e\u043a\u043e", "Camel Milk"),
            new Entry("item.milk_cow", "\u041a\u043e\u0440\u043e\u0432\u044c\u0435 \u043c\u043e\u043b\u043e\u043a\u043e", "Cow Milk"),
            new Entry("item.milk_donkey", "\u041e\u0441\u043b\u0438\u043d\u043e\u0435 \u043c\u043e\u043b\u043e\u043a\u043e", "Donkey Milk"),
            new Entry("item.millet", "\u041f\u0448\u0435\u043d\u043e", "Millet"),
            new Entry("item.orange", "\u0410\u043f\u0435\u043b\u044c\u0441\u0438\u043d", "Orange"),
            new Entry("item.pear", "\u0413\u0440\u0443\u0448\u0430", "Pear"),
            new Entry("item.plum", "\u0421\u043b\u0438\u0432\u0430", "Plum"),
            new Entry("item.radish", "\u0420\u0435\u0434\u0438\u0441", "Radish"),
            new Entry("item.stone", "\u041a\u0430\u043c\u0435\u043d\u044c", "Stone"),
            new Entry("item.sunfish", "\u0421\u043e\u043b\u043d\u0435\u0447\u043d\u0438\u043a", "Sunfish"),
            new Entry("item.tomato", "\u0422\u043e\u043c\u0430\u0442", "Tomato"),
            new Entry("item.wood", "\u0414\u0435\u0440\u0435\u0432\u043e", "Wood"),
            new Entry("item.wool_alpaca", "\u0428\u0435\u0440\u0441\u0442\u044c \u0430\u043b\u044c\u043f\u0430\u043a\u0438", "Alpaca Wool"),
            new Entry("item.wool_alpaca_white", "\u0411\u0435\u043b\u0430\u044f \u0448\u0435\u0440\u0441\u0442\u044c \u0430\u043b\u044c\u043f\u0430\u043a\u0438", "White Alpaca Wool"),
            new Entry("item.wool_fox", "\u041b\u0438\u0441\u044c\u044f \u0448\u0435\u0440\u0441\u0442\u044c", "Fox Wool"),
            new Entry("quest.plant_crops", "\u041f\u043e\u0441\u0430\u0434\u0438\u0442\u044c \u0440\u0430\u0441\u0442\u0435\u043d\u0438\u044f", "Plant crops"),
            new Entry("quest.water_crops", "\u041f\u043e\u043b\u0438\u0442\u044c \u0440\u0430\u0441\u0442\u0435\u043d\u0438\u044f", "Water crops"),
            new Entry("quest.harvest_crops", "\u0421\u043e\u0431\u0440\u0430\u0442\u044c \u0443\u0440\u043e\u0436\u0430\u0439", "Harvest crops"),
            new Entry("quest.sell_items", "\u041f\u0440\u043e\u0434\u0430\u0442\u044c \u043f\u0440\u0435\u0434\u043c\u0435\u0442\u044b", "Sell items"),
            new Entry("quest.upgrade_silo", "\u0423\u043b\u0443\u0447\u0448\u0438\u0442\u044c \u0441\u0438\u043b\u043e\u0441", "Upgrade the silo"),
            new Entry("quest.hire_farmer", "\u041d\u0430\u043d\u044f\u0442\u044c \u0444\u0435\u0440\u043c\u0435\u0440\u0430", "Hire a farmer"),
            new Entry("quest.collect_animal_product", "\u0421\u043e\u0431\u0440\u0430\u0442\u044c \u043f\u0440\u043e\u0434\u0443\u043a\u0442 \u0436\u0438\u0432\u043e\u0442\u043d\u043e\u0433\u043e", "Collect animal product"),
            new Entry("quest.catch_fish", "\u041f\u043e\u0439\u043c\u0430\u0442\u044c \u0440\u044b\u0431\u0443", "Catch a fish"),
            new Entry("quest.collect_item_format", "\u0421\u043e\u0431\u0440\u0430\u0442\u044c {0}", "Collect {0}"),
            new Entry("quest.unlock_island_one", "\u041e\u0442\u043a\u0440\u044b\u0442\u044c \u043d\u043e\u0432\u044b\u0439 \u043e\u0441\u0442\u0440\u043e\u0432", "Unlock a new island"),
            new Entry("quest.unlock_islands_format", "\u041e\u0442\u043a\u0440\u044b\u0442\u044c \u043e\u0441\u0442\u0440\u043e\u0432\u0430: {0}", "Unlock {0} new islands"),
            new Entry("progress.milk_format", "\u0414\u043e\u0438\u043c: {0}", "Milk the {0}!"),
            new Entry("progress.shear_wool", "\u0421\u0442\u0440\u0438\u0433\u0438 \u0448\u0435\u0440\u0441\u0442\u044c!", "Shear the wool!"),
            new Entry("reward.title.coins", "\u041c\u043e\u043d\u0435\u0442\u044b", "Coins"),
            new Entry("reward.title.diamonds", "\u0410\u043b\u043c\u0430\u0437\u044b", "Diamonds"),
            new Entry("reward.rarity.common", "\u041e\u0431\u044b\u0447\u043d\u0430\u044f", "Common"),
            new Entry("reward.rarity.uncommon", "\u041d\u0435\u043e\u0431\u044b\u0447\u043d\u0430\u044f", "Uncommon"),
            new Entry("reward.rarity.rare", "\u0420\u0435\u0434\u043a\u0430\u044f", "Rare"),
            new Entry("reward.rarity.epic", "\u042d\u043f\u0438\u0447\u0435\u0441\u043a\u0430\u044f", "Epic"),
            new Entry("reward.rarity.legendary", "\u041b\u0435\u0433\u0435\u043d\u0434\u0430\u0440\u043d\u0430\u044f", "Legendary"),
            new Entry("reward.coins_format", "+{0} \u043c\u043e\u043d\u0435\u0442", "+{0} coins"),
            new Entry("reward.diamonds_format", "+{0} \u0430\u043b\u043c\u0430\u0437\u043e\u0432", "+{0} diamonds"),
            new Entry("reward.booster_format", "{0} {1} \u043d\u0430 {2}", "{0} {1} for {2}"),
            new Entry("reward.chest", "\u0421\u0443\u043d\u0434\u0443\u043a", "Chest"),
            new Entry("chest.cosmetic_chest", "\u0421\u0443\u043d\u0434\u0443\u043a \u043a\u0430\u0441\u0442\u043e\u043c\u0438\u0437\u0430\u0446\u0438\u0438", "Cosmetic Chest"),
            new Entry("reward.new_item_format", "\u041d\u043e\u0432\u044b\u0439 \u043f\u0440\u0435\u0434\u043c\u0435\u0442: {0}", "New item: {0}"),
            new Entry("booster.money", "\u0414\u0435\u043d\u044c\u0433\u0438", "Money"),
            new Entry("booster.harvest", "\u0421\u0431\u043e\u0440", "Harvest"),
            new Entry("booster.speed", "\u0421\u043a\u043e\u0440\u043e\u0441\u0442\u044c", "Speed"),
            new Entry("booster.order_income", "\u0434\u043e\u0445\u043e\u0434 \u0441 \u0437\u0430\u043a\u0430\u0437\u043e\u0432", "order income"),
            new Entry("booster.crop_growth", "\u0440\u043e\u0441\u0442 \u0440\u0430\u0441\u0442\u0435\u043d\u0438\u0439", "crop growth"),
            new Entry("booster.player_speed", "\u0441\u043a\u043e\u0440\u043e\u0441\u0442\u044c \u0438\u0433\u0440\u043e\u043a\u0430", "player speed"),
            new Entry("booster.default", "\u0431\u0443\u0441\u0442\u0435\u0440", "booster"),
            new Entry("customization.category.hair", "\u0412\u043e\u043b\u043e\u0441\u044b", "Hair"),
            new Entry("customization.category.face", "\u041b\u0438\u0446\u043e", "Face"),
            new Entry("customization.category.head", "\u0413\u043e\u043b\u043e\u0432\u0430", "Head"),
            new Entry("customization.category.hats", "\u0428\u043b\u044f\u043f\u044b", "Hats"),
            new Entry("customization.category.head_accessories", "\u0410\u043a\u0441. \u0433\u043e\u043b\u043e\u0432\u044b", "Head Accessories"),
            new Entry("customization.category.beards", "\u0411\u043e\u0440\u043e\u0434\u044b", "Beards"),
            new Entry("customization.category.glasses", "\u041e\u0447\u043a\u0438", "Glasses"),
            new Entry("customization.category.face_accessories", "\u0410\u043a\u0441\u0435\u0441\u0441\u0443\u0430\u0440\u044b", "Face Accessories"),
            new Entry("customization.category.clothes", "\u041e\u0434\u0435\u0436\u0434\u0430", "Clothes"),
            new Entry("customization.category.bottoms", "\u041d\u0438\u0437", "Bottoms"),
            new Entry("customization.category.shoes", "\u041e\u0431\u0443\u0432\u044c", "Shoes"),
            new Entry("customization.category.gloves", "\u041f\u0435\u0440\u0447\u0430\u0442\u043a\u0438", "Gloves"),
            new Entry("customization.category.socks", "\u041d\u043e\u0441\u043a\u0438", "Socks"),
            new Entry("customization.category.other", "\u0414\u0440\u0443\u0433\u043e\u0435", "Other"),
        };

        private static readonly Dictionary<string, Entry> EntriesByKey = CreateIndex();

        public static bool TryGet(string key, GameLanguage language, out string value)
        {
            value = null;

            if (string.IsNullOrWhiteSpace(key) || !EntriesByKey.TryGetValue(key, out Entry entry))
                return false;

            value = language == GameLanguage.Russian ? entry.Russian : entry.English;
            return !string.IsNullOrEmpty(value);
        }

        private static Dictionary<string, Entry> CreateIndex()
        {
            var result = new Dictionary<string, Entry>(StringComparer.Ordinal);
            for (int i = 0; i < Entries.Length; i++)
                result[Entries[i].Key] = Entries[i];

            return result;
        }
    }
}
