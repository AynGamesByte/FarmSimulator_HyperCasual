# Goal
Finish six UI issues: reward day language, worker icon/yield, special goods scrollbar, habitat close button, kitchen language/flour icon, and workbench spacing.

# Relevant Files
DailyLoginRewardConfig.asset; WorkerHouseWindow.cs/.prefab; GameplayUiPrefabBuilder.cs; SpecialGoodsShopWindow.prefab; SpecialGoodsShopPrefabBuilder.cs; AnimalHabitatWindow.cs; KitchenWindow.cs; Flour.asset and Flour.png; WorkbenchWindow.cs.

# Established Facts
Daily reward asset titles were hardcoded Russian. Kitchen static progress header and upgrade hint were not refreshed on language change. Flour used Millet.png; windmill output and kitchen ingredients both read the shared Flour ItemData icon. Worker UI used blue Portrait_Farmer.png although workersPerk.png already exists. Special goods ScrollRect had no scrollbar. Workbench stat row positions are set in RefreshStatRows at runtime. Habitat's new button is nested under CloseButton/CloseButton.

# Decisions
Keep UI structure in prefabs. Reuse workersPerk.png. Add a generated transparent flour sprite to the shared Flour ItemData. Add a serialized Scrollbar to SpecialGoodsShopWindow and mirror it in its editor builder.

# Completed
Added English/Russian localized daily titles; simplified worker yield; replaced worker portrait; linked nested habitat CloseButton; localized kitchen static progress header, empty state, and upgrade hint; added Flour.png and linked Flour.asset; lowered workbench stat rows; added shop scrollbar and updated prefab builder.

# Next
Open a WebGL build in Unity to confirm visuals, English labels, scrolling, and button response. No commit or push.

# Issues
Targeted diff check, scrollbar YAML references, 10 catalog offers, daily labels, flour GUID, and PNG alpha passed. Unity Editor has not been run; prior MSBuild attempt was blocked before game compilation by missing Unity PackageCache source-generator DLLs.
