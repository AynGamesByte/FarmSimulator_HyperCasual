exec(open('tmp/hud_hover_inventory.py',encoding='utf-8-sig').read().split("print('ROOT HUD BUTTONS:')")[0])
for i,b in blocks.items():
 if 'OpenCustomization' in b or 'Customization' in b:
  print('customization reference',i,ref(b,'m_GameObject'),b[:300])
