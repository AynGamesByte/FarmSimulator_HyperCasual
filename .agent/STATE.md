# Goal
Finish the order-board behavior so it maintains a 20-minute hidden order pool while showing exactly three orders, then continue adapting remaining UI windows to prefab edits.

# Relevant Files
- `Assets/FarmingIsland/Prefabs/UI/OrderBoardWindow.prefab`
- `Assets/FarmingIsland/Prefabs/UI/UIManager.prefab`
- `Assets/FarmingIsland/Scripts/UI/OrderBoard/OrderBoardWindow.cs`
- `Assets/FarmingIsland/Scripts/Localization/LocalizationDefaults.cs`
- `Assets/FarmingIsland/Scripts/Orders/OrderBoard.cs`
- `Assets/FarmingIsland/Scripts/Data/GameData.cs`
- `Assets/FarmingIsland/Resources/UI/MerchantWindow.prefab`
- `Assets/FarmingIsland/Scripts/UI/Merchant/MerchantWindow.cs`
- `Assets/FarmingIsland/Resources/UI/WorkerHouseWindow.prefab`
- `Assets/FarmingIsland/Scripts/UI/Farming/WorkerHouseWindow.cs`

# Established Facts
- UI windows are authored in prefabs; runtime scripts should bind and update them, not reconstruct their hierarchy.
- The stray `New Text` on the order board was an added child override on the nested `OrderBoardWindow` instance in `UIManager.prefab`, not part of an order slot.
- The user's replacement order-board close button is still named `Panel/CloseButton` and contains a `Button` component.
- Order refresh remains gameplay-driven by `OrderBoard.RefreshIfDue`; removing the visible countdown does not remove batch refresh behavior.
- The old implementation used `activeOrders` as both the saved batch and the visible list, exposed up to ten orders, generated replacements only after completion, and left an empty slot after removal.
- The workspace has unrelated/user-authored changes in several UI prefabs, `CloseButton.prefab`, and `Level01.unity`; preserve them.

# Decisions
- Remove all visible order-board countdown output, including the empty-state countdown, while retaining periodic order refresh.
- Use a localized static `No available orders` empty state when resources are available but no orders are shown.
- Keep the user's current order-card layout unchanged.
- A refreshed pool contains one randomized order for every currently available eligible item type; only its first three entries are sent to the window.
- Completing or removing an order consumes that pool entry and reveals the next saved entry. The pool is regenerated only when its 20-minute refresh is due.
- A queued replacement overwrites the vacated visible index instead of shifting the other two cards.
- Card replacement uses the window animation timings/eases: scale out over 0.14s with `InBack`, rebind, then scale in over 0.24s with `OutBack` on unscaled time.

# Completed
- Removed the order-board subtitle/timer object from `OrderBoardWindow.prefab` and stopped creating/updating it in code.
- Rebound the replacement order-board close button in the prefab; `Show` continues to install its close listener.
- Removed the stray `New Text` object and its broken `emptyStateText` override from the nested order-board instance in `UIManager.prefab`.
- Added RU/EN localization for the static no-active-orders message.
- Unity script compilation completed successfully after the changes.
- Added a versioned order-pool migration so legacy/empty pools regenerate immediately instead of waiting for their old timer.
- Split the saved pool from the three-item visible list and made both completion and removal reveal the next pooled order.
- Kept unaffected order cards in place during replacement and added an interruptible per-card scale-out/scale-in animation with input locked until it settles.
- Previously updated Worker House and Merchant window bindings/layout behavior; their files remain modified in the workspace.

# Next
- User should smoke-test all three positions in Play Mode: remove/complete the middle card, verify only that card animates and the other two do not move, then repeat rapidly/while closing the window.
- Continue to the next UI window requested by the user.

# Issues
- Runtime interaction was not exercised by Codex; validation was static plus a successful Unity compilation.
