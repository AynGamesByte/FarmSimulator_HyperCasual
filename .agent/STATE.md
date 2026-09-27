# Goal
Give the three merchant roles fixed, prefab-authored outfits and expand deterministic farmer appearances to six distinct tops.

# Relevant Files
- `Assets/FarmingIsland/Prefabs/Farming/Farmer.prefab`
- `Assets/FarmingIsland/Prefabs/Characters/Merchant.prefab`
- `Assets/FarmingIsland/Prefabs/Characters/Skipper.prefab`
- `Assets/FarmingIsland/Prefabs/Buildings/Dock.prefab`
- `Assets/FarmingIsland/Prefabs/Buildings/Stall01.prefab` through `Stall11.prefab`
- `Assets/FarmingIsland/Scenes/Level01.unity`
- `Assets/FarmingIsland/Scripts/Farming/FarmerAppearance.cs`
- `Assets/FarmingIsland/Scripts/Farming/Farmer.cs`
- `Assets/FarmingIsland/Scripts/Farming/FarmWorkerHouse.cs`
- `Assets/FarmingIsland/Scripts/Customization/PlayerCustomizationView.cs`
- `Assets/FarmingIsland/Scripts/Editor/CustomizationItemIdDrawer.cs`

# Established Facts
- All characters use the Cute Characters `Base_Model`; its source has visible test renderers in many equipment slots.
- The project has a compatible 229-item customization catalog and renderer/bone remapping in `PlayerCustomizationView`.
- `FarmWorkerHouse.HouseId` is the stable per-farm identifier used for deterministic farmer appearance.
- Ordinary merchants are embedded separately in 11 Stall prefabs; the clothing merchant uses Dock/Skipper; `SpecialGoodsMerchant` is a Level01 override of Dock.
- The workspace contains unrelated/user-authored changes; preserve them and do not commit.

# Decisions
- Farmers share `Pants_06`, `Shoe_Sneakers_12`, and `Gloves_07`; six built-in variants use `Outwear_34`, `14`, `13`, `42`, `35`, or `27`.
- `Automatic` uses a stable FNV-1a hash of `HouseId`; no runtime randomness.
- Each `FarmWorkerHouse` exposes `Automatic`, six named variants, and `Custom`.
- Ordinary merchant: brown coat/trousers/boots and top hat.
- Clothing merchant: blue-white sailor outfit and cap.
- Special-goods merchant: purple outfit and crown.
- Fixed NPC outfits are baked as serialized renderers, with no runtime appearance component.

# Completed
- Added `FarmerAppearance`, deterministic selection, custom presets, and Inspector item dropdowns.
- Integrated farmer appearance into worker-house and legacy initialization.
- Rebuilt `Farmer.prefab`, preserving the user's Body mesh override; its authored preview uses the yellow farmer top.
- Baked fixed five-piece outfits into Merchant, Skipper, Dock, and all 11 Stall prefabs; each has 13 base test renderers disabled.
- Baked a distinct five-piece special-goods outfit as a Level01 prefab-instance override and disabled its inherited Dock outfit.
- Expanded farmer selection to six complete variants with six different tops.
- Unity compilation succeeded after all temporary migration code was removed.

# Next
- User can inspect the three NPC roles in Level01 and choose `Worker Appearance > Appearance Variant` per farm.
- For `Custom`, expand `Custom Appearance` and select each item from its dropdown.

# Issues
- Full gameplay movement/animation was not run after the final bake; serialization, renderer binding, item counts, scene overrides, and compilation were validated in Edit Mode.
