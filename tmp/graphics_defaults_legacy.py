from pathlib import Path
p=Path('Assets/FarmingIsland/Scripts/Data/SaveManager.cs');raw=p.read_bytes();s=raw.decode('utf-8-sig')
old='''            int version = versionToken?.Value<int>() ?? 0;'''
new='''            JObject savedSettings = document["Settings"] as JObject;
            JToken graphicsChoice = savedSettings?[nameof(UserSettingsData.GraphicsChangedByPlayer)];
            if (graphicsChoice != null && graphicsChoice.Type != JTokenType.Boolean)
                throw new JsonException("Invalid graphics preference marker.");
            bool missingGraphicsChoice = savedSettings != null && graphicsChoice == null;
            int version = versionToken?.Value<int>() ?? 0;'''
assert s.count(old)==1;s=s.replace(old,new)
old='''                || document["Settings"].Type == JTokenType.Null;
            parsed.EnsureDefaults();
            return parsed;'''
new='''                || document["Settings"].Type == JTokenType.Null || missingGraphicsChoice;
            parsed.EnsureDefaults();
            if (missingGraphicsChoice)
            {
                // Older saves did not record whether High was a default or a manual
                // choice. Preserve any existing graphics values instead of guessing.
                parsed.Settings.GraphicsChangedByPlayer = savedSettings["GraphicsQuality"] != null
                    || savedSettings["RenderScale"] != null || savedSettings["ShadowsEnabled"] != null;
            }
            return parsed;'''
assert s.count(old)==1;s=s.replace(old,new)
newline='\r\n' if b'\r\n' in raw else '\n';p.write_bytes(s.replace('\r\n','\n').replace('\n',newline).encode('utf-8'))
print('Legacy profiles conservatively retain existing graphics; absent graphics stays automatic.')
