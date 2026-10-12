from pathlib import Path
import re
p=Path('Assets/FarmingIsland/Prefabs/UI/UIManager.prefab');s=p.read_text(encoding='utf-8-sig')
blocks={int(i):b for _,i,b in re.findall(r'^--- !u!(\d+) &(-?\d+)\n(.*?)(?=^--- !u!|\Z)',s,re.M|re.S)}
def value(b,name):
 m=re.search(r'^  '+re.escape(name)+r': (.*)$',b,re.M);return m.group(1) if m else ''
def ref(b,name):
 m=re.search(r'^  '+re.escape(name)+r': \{fileID: (-?\d+)',b,re.M);return int(m.group(1)) if m else 0
names={i:value(b,'m_Name') for i,b in blocks.items() if b.startswith('GameObject:')}
trans={ref(b,'m_GameObject'):i for i,b in blocks.items() if b.startswith(('RectTransform:','Transform:'))}
def path(go):
 ns=[names.get(go,str(go))];t=blocks.get(trans.get(go,0),'');par=ref(t,'m_Father')
 while par in blocks:
  go=ref(blocks[par],'m_GameObject');ns.insert(0,names.get(go,str(go)));par=ref(blocks[par],'m_Father')
 return '/'.join(ns)
print('ROOT HUD BUTTONS:')
for i,b in blocks.items():
 if 'guid: 4e29b1a8efbd4b44bb3f3716e73f07ff' in b:
  go=ref(b,'m_GameObject');chain=path(go)
  if chain.count('/')<=3: print(chain, 'buttonId='+str(i))
print('PERK BLOCK LINKS:')
for name in ['ExperienceHUD','PerkClickArea','LevelText','ExperienceSlider','Slider','LevelBackground','ExperienceBar']:
 for go,n in names.items():
  if n==name:
   t=blocks[trans[go]];print(path(go), 'go='+str(go),'rect='+str(trans[go]),'scale='+value(t,'m_LocalScale'),'pos='+value(t,'m_AnchoredPosition'))
for i,b in blocks.items():
 if 'inventoryButton:' in b and 'huds:' in b:
  print('HUD LIST:');chunk=b.split('  huds:\n',1)[1].split('  woodHudItem:',1)[0]
  for go in re.findall(r'fileID: (\d+)',chunk):print(path(int(go)))
print('SCENE PREFAB REFERENCES:')
for scene in ['Level01','_LevelTemplate','Level02','Level03']:
 txt=Path('Assets/FarmingIsland/Scenes/'+scene+'.unity').read_text(encoding='utf-8-sig')
 for guid in ['35ef21b59712adb4bb066d5ba6c2c348','763c9549476c9874baf55d4f5a09bbef']:
  print(scene,guid,'referenced='+str(guid in txt))
