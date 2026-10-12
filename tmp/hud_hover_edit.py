from pathlib import Path
import shutil
p=Path('Assets/FarmingIsland/Scripts/UI/GameFeel/GameFeelManager.cs')
b=Path('tmp/hud-hover-before/GameFeelManager.cs');b.parent.mkdir(parents=True,exist_ok=True)
if not b.exists():shutil.copy2(p,b)
s=p.read_text(encoding='utf-8-sig')
old='''            Tween punch = null;
            punch = target'''
new='''            // Finish hover first so the punch returns to the current hover scale.
            target.GetComponent<UIHoverScale>()?.CompleteAnimation();

            Tween punch = null;
            punch = target'''
assert s.count(old)==1;s=s.replace(old,new)
marker='''        private void Configure(UIManager owner)'''
insert='''        internal void CompleteTargetPunch(RectTransform target)
        {
            if (target == null) return;
            if (targetPunches.TryGetValue(target.GetInstanceID(), out Tween punch)
                && punch != null && punch.IsActive())
                punch.Complete();
        }

'''
assert s.count(marker)==1;s=s.replace(marker,insert+marker)
newline='\r\n' if b'\r\n' in p.read_bytes() else '\n'
p.write_bytes(s.replace('\r\n','\n').replace('\n',newline).encode('utf-8'))
p=Path('Assets/FarmingIsland/Prefabs/UI/UIManager.prefab');b=Path('tmp/hud-hover-before/UIManager.prefab')
if not b.exists():shutil.copy2(p,b)
print('Hover behaviour created; existing inventory punch coordinated. Prefab backed up.')
