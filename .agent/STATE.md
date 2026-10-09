# Goal
Restore the kitchen and stone cutter visuals preceding the rejected new models.

# Relevant Files
Assets/FarmingIsland/Prefabs/MyBuildings/kitchen.prefab; Assets/FarmingIsland/Prefabs/MyBuildings/stoneCutter.prefab.

# Established Facts
These two prefabs were unchanged before the model replacement. Root settings were verified unchanged before restoring their previous serialized data. Previous kitchen and stone cutter model assets and meta files were preserved throughout.

# Decisions
Undo only the rejected model work. Keep earlier audio, farming and other user edits. No commits, branches or destructive Git commands.

# Completed
Restored both previous prefabs and removed the new model assets, standalone prefabs, authoring source, previews and editor builder created for the rejected variant.

# Next
No remaining work. Unity Assets Refresh invoked; both prefab files verified identical to their previous versions.

# Issues
None.
