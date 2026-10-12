from pathlib import Path
import re
before=Path('tmp/hud-hover-before/UIManager.prefab').read_text(encoding='utf-8-sig')
after=Path('Assets/FarmingIsland/Prefabs/UI/UIManager.prefab').read_text(encoding='utf-8-sig')
def blocks(text):return {int(i):b for _,i,b in re.findall(r'^--- !u!(\d+) &(-?\d+)(?: stripped)?\n(.*?)(?=^--- !u!|\Z)',text,re.M|re.S)}
a=blocks(before);b=blocks(after);changes=[]
for fid,old in a.items():
 new=b.get(fid)
 if new is None:raise RuntimeError('Existing object removed '+str(fid))
 if old!=new:changes.append((fid,old.splitlines()[0],re.search(r'm_Name: (.*)',old).group(1) if 'm_Name:' in old else ''))
 if old.startswith('RectTransform:') and old!=new:raise RuntimeError('Existing RectTransform changed '+str(fid))
print('Existing objects changed:',changes)
print('New components:',len(b.keys()-a.keys()))
print('All existing RectTransform data and IDs preserved.')
