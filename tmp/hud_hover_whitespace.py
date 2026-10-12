from pathlib import Path
import re, subprocess
p=Path('Assets/FarmingIsland/Prefabs/UI/UIManager.prefab')
raw=p.read_bytes();s=raw.decode('utf-8-sig')
guid=re.search(r'^guid: (\w+)',Path('Assets/FarmingIsland/Scripts/UI/GameFeel/UIHoverScale.cs.meta').read_text(),re.M).group(1)
count=0
def clean(m):
 global count
 b=m.group(0)
 if 'guid: '+guid in b:
  b=re.sub(r'(?m)^  m_Name: +$', '  m_Name:', b);count+=1
 return b
s=re.sub(r'^--- !u!114 &[^\n]+\n[\s\S]*?(?=^--- !u!|\Z)',clean,s,flags=re.M)
newline='\r\n' if b'\r\n' in raw else '\n'
p.write_bytes(s.replace('\r\n','\n').replace('\n',newline).encode('utf-8'))
r=subprocess.run(['git','diff','--check','--','Assets/FarmingIsland/Prefabs/UI/UIManager.prefab','Assets/FarmingIsland/Scripts/UI/GameFeel/GameFeelManager.cs'],capture_output=True,text=True)
print('Only new hover component whitespace cleaned:',count)
print('diff-check exit:',r.returncode);print(r.stdout.strip())
