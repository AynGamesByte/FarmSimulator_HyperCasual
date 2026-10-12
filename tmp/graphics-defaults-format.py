from pathlib import Path
base=Path('tmp/graphics-defaults-before')
for rel in ['Assets/FarmingIsland/Scripts/Core/GraphicsManager.cs','Assets/FarmingIsland/Scripts/Data/GameData.cs','Assets/FarmingIsland/Scripts/Data/SaveManager.cs','Assets/FarmingIsland/Scripts/UI/SettingsWindow.cs']:
    p=Path(rel)
    original=(base/rel).read_bytes()
    text=p.read_text(encoding='utf-8-sig')
    newline='\r\n' if b'\r\n' in original else '\n'
    encoded=text.replace('\n',newline).encode('utf-8')
    if original.startswith(b'\xef\xbb\xbf'): encoded=b'\xef\xbb\xbf'+encoded
    if p.read_bytes()!=encoded: p.write_bytes(encoded)
print('Source newline/BOM format preserved from pre-task backups.')
