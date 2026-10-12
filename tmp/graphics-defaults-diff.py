from pathlib import Path
import difflib
base=Path('tmp/graphics-defaults-before')
for rel in ['Assets/FarmingIsland/Scripts/Core/GraphicsManager.cs','Assets/FarmingIsland/Scripts/Data/GameData.cs','Assets/FarmingIsland/Scripts/Data/SaveManager.cs','Assets/FarmingIsland/Scripts/UI/SettingsWindow.cs']:
    before=(base/rel).read_text(encoding='utf-8-sig').splitlines()
    after=Path(rel).read_text(encoding='utf-8-sig').splitlines()
    print('\n'.join(difflib.unified_diff(before,after,fromfile=rel+' (before task)',tofile=rel,n=2)))
