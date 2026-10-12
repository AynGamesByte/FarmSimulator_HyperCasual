exec(open('tmp/hud_hover_inventory.py',encoding='utf-8-sig').read().split("print('ROOT HUD BUTTONS:')")[0])
for i,b in blocks.items():
 go=ref(b,'m_GameObject')
 if go in names and '/ExperienceHUD/' in path(go) and 'm_RaycastTarget:' in b:
  print(path(go),'raycast='+value(b,'m_RaycastTarget'))
