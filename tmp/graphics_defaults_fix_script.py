from pathlib import Path
p=Path('tmp/graphics_defaults_edit.py');s=p.read_text(encoding='utf-8-sig')
s=s.replace("p=paths[1];s=load(p)","p=paths[1];s=load(p)\ns=s.replace('        // False means choose the preset from the GamePush device at each startup.\\n        public bool GraphicsChangedByPlayer;\\n','')")
s=s.replace("s=replace(s,'''            SaveManager.Settings.RenderScale = renderScale;", "s=replace(s,'''            CurrentRenderScale = renderScale;\n            SaveManager.Settings.RenderScale = renderScale;")
s=s.replace("''','''            SaveManager.Settings.GraphicsChangedByPlayer = true;\n            SaveManager.Settings.RenderScale = renderScale;", "''','''            CurrentRenderScale = renderScale;\n            SaveManager.Settings.GraphicsChangedByPlayer = true;\n            SaveManager.Settings.RenderScale = renderScale;")
s=s.replace('source = "saved player choice";', 'source = "saved graphics settings";')
p.write_text(s,encoding='utf-8')
