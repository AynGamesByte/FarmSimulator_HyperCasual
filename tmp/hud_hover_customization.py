exec(open('tmp/hud_hover_inventory.py',encoding='utf-8-sig').read().split("print('ROOT HUD BUTTONS:')")[0])
for i,b in blocks.items():
 if 'm_SourcePrefab:' in b:print('nested prefab',i,ref(b,'m_SourcePrefab'),re.search(r'm_SourcePrefab: ([^\n]+)',b).group(1))
for i,b in blocks.items():
 if b.startswith('GameObject:') and 'Custom' in value(b,'m_Name'):print('object',i,value(b,'m_Name'))
