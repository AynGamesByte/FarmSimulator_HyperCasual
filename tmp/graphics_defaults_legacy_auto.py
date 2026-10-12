from pathlib import Path
p=Path('Assets/FarmingIsland/Scripts/Data/SaveManager.cs');raw=p.read_bytes();s=raw.decode('utf-8-sig')
old='''            if (missingGraphicsChoice)
            {
                // Older saves did not record whether High was a default or a manual
                // choice. Preserve any existing graphics values instead of guessing.
                parsed.Settings.GraphicsChangedByPlayer = savedSettings["GraphicsQuality"] != null
                    || savedSettings["RenderScale"] != null || savedSettings["ShadowsEnabled"] != null;
            }'''
new='''            // Pre-release profiles without this marker adopt device defaults;
            // the user explicitly allowed resetting their old graphics preferences.
            if (missingGraphicsChoice) parsed.Settings.GraphicsChangedByPlayer = false;'''
assert s.count(old)==1;s=s.replace(old,new);newline='\r\n' if b'\r\n' in raw else '\n';p.write_bytes(s.replace('\r\n','\n').replace('\n',newline).encode('utf-8'))
print('Legacy graphics now migrate to automatic device defaults, as requested.')
