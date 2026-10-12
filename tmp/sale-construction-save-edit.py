from pathlib import Path
changes={
'Assets/FarmingIsland/Scripts/Data/SaveManager.cs':('private const float AutosaveInterval = 30f;','private const float AutosaveInterval = 15f;'),
'Assets/FarmingIsland/Scripts/UI/Merchant/MerchantWindow.cs':('            IslandManager.Instance.RequestSaveCheckpoint();','            SaveManager.Instance?.SaveNow(reason: "merchant sale");'),
'Assets/FarmingIsland/Scripts/Buildings/BuildingManager.cs':('            IslandManager.Instance?.SaveGameNow();','            SaveManager.Instance?.SaveNow(reason: $"construction: {site.SiteId}");')
}
for rel,(old,new) in changes.items():
    p=Path(rel); original=p.read_bytes()
    backup=Path('tmp/sale-construction-save-before')/rel
    backup.parent.mkdir(parents=True,exist_ok=True)
    assert not backup.exists(),backup
    backup.write_bytes(original)
    assert original.count(old.encode('utf-8'))==1,(rel,old)
    p.write_bytes(original.replace(old.encode('utf-8'),new.encode('utf-8')))
print('15-second autosave, important merchant sale, construction ID in save reason.')
