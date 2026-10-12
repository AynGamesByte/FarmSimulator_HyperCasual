exec(open('tmp/hud_hover_inventory.py',encoding='utf-8-sig').read().split("print('ROOT HUD BUTTONS:')")[0])
root=next(go for go,name in names.items() if name=='ExperienceHUD');rootrect=trans[root]
children=[i for i,b in blocks.items() if b.startswith('RectTransform:') and ref(b,'m_Father')==rootrect]
print('PERK CHILDREN:')
for i in children:
 go=ref(blocks[i],'m_GameObject');print(names.get(go),i,value(blocks[i],'m_AnchorMin'),value(blocks[i],'m_AnchorMax'),value(blocks[i],'m_AnchoredPosition'))
print('PERK RECT SCENE OVERRIDES:')
for scene in ['Level01','_LevelTemplate','Level02','Level03']:
 txt=Path('Assets/FarmingIsland/Scenes/'+scene+'.unity').read_text(encoding='utf-8-sig');found=[]
 for m in re.finditer(r'- target: \{fileID: (-?\d+), guid: 35ef21b59712adb4bb066d5ba6c2c348,[\s\S]*?\n      propertyPath: ([^\n]+)\n      value: ([^\n]*)',txt):
  if int(m.group(1)) in children:found.append(m.groups())
 print(scene,found)
