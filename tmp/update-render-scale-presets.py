from pathlib import Path
p = Path('Assets/FarmingIsland/Scripts/Core/GraphicsManager.cs')
content = p.read_bytes()
for before, after in [(b'case GraphicsQualityPreset.Low: return 0.6f;', b'case GraphicsQualityPreset.Low: return 0.8f;'), (b'case GraphicsQualityPreset.Medium: return 0.75f;', b'case GraphicsQualityPreset.Medium: return 0.85f;')]:
    assert content.count(before) == 1, before
    content = content.replace(before, after)
p.write_bytes(content)
p = Path('.agent/SAVE_REFACTOR.md')
content = p.read_text(encoding='utf-8')
anchor = 'Ambient Occlusion включён в обоих пресетах;'
assert content.count(anchor) == 1
content = content.replace(anchor, 'Render scale пресетов: Low — 0,8; Medium — 0,85; High — 0,9; Ultra — 1,0. Эти значения применяются при выборе пресета; ранее сохранённый ручной render scale восстанавливается, поэтому для перехода на новые значения нужно повторно выбрать Low/Medium. Правка двух значений проверена статически; прежние 19 проверок ниже выполнялись до неё.\n\n' + anchor)
p.write_text(content,encoding='utf-8')
print('Updated Low=0.8 and Medium=0.85; High=0.9 and Ultra=1 unchanged.')
