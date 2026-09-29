# Goal
Check every UI rewarded-ad button for layout gaps when the platform cannot show rewarded ads, and fix any clear gaps.

# Relevant Files
Assets/FarmingIsland/Scripts/UI/Production/ProductionWindow.cs; UI/Silo/SiloUpgrade.cs, FarmerUpgrade.cs; UI/Rewards/RewardedRewardChoiceWindow.cs; Prefabs/UI/UIManager.prefab, FarmerUpgrade.prefab.

# Established Facts
Rewarded buttons are used by ProductionWindow, the silo upgrade row, farmer upgrade rows, and RewardedRewardChoiceWindow. ProductionWindow already enlarges/repositions Collect when rewards are unsupported. Silo and farmer rows place rewarded and regular upgrade buttons side by side; when the rewarded button hides, the regular button stays narrow at the right. RewardedRewardChoiceWindow.Show returns false when unsupported, and daily/playtime callers directly award the normal reward.

# Decisions
Reuse existing silo and farmer upgrade buttons. Stretch each regular button to occupy the hidden rewarded button's horizontal slot, restoring authored width when rewarded ads are available. Leave RewardedRewardChoiceWindow untouched because it is not shown on unsupported platforms.

# Completed
Updated SiloUpgrade.cs and FarmerUpgrade.cs. Editor and WebGL C# compilation and diff check pass.

# Next
User can inspect silo/farmer windows visually in Play Mode on supported and unsupported platforms. No commit or push.

# Issues
Play Mode visual verification was not run from this environment.
