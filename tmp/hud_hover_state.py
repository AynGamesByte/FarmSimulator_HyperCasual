from pathlib import Path
p=Path('.agent/STATE.md');s=p.read_text(encoding='utf-8-sig')
s=s.replace('Completed targeted audit and fix of repeatable GamePush purchases after the saves refactor. User will perform real browser/game verification; no broad QA resumed.','Completed HUD hover polish: 6% scale over0.15s on existing HUD buttons and the perk block, returning on exit/disable/focus loss. Prior saves/purchase audit completed; user owns real browser/game verification.')
s=s.replace('# Relevant Files\n','# Relevant Files\nUI/GameFeel/UIHoverScale.cs and GameFeelManager.cs; Prefabs/UI/UIManager.prefab. Local HUD setup evidence in tmp/hud-hover-setup.txt.\n')
s=s.replace('# Completed\n','# Completed\nHUD hover authored onto five existing navbar buttons and PerkClickArea in the UIManager prefab. Perk slider/level/points scale around click-area centre; floating XP popup retains its own animation. Read-only perk graphics pass raycasts through to the click area. Existing RectTransforms, IDs, hierarchy and scene overrides unchanged. Native Unity compilation and targeted prefab position/reference inspection passed; no PlayMode/browser test. Existing inventory punch completes safely when hover changes; hover completes before a new punch starts. Temporary Editor setup asset/meta removed.\n')
s=s.replace('# Next\n','# Next\nUser visual check of HUD hover, pointer exit, inventory feedback and perk opening in browser.\n')
p.write_text(s,encoding='utf-8')
print('Compact state updated.')
