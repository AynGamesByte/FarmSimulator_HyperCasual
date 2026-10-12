from pathlib import Path
for name in ['tmp/HudHoverPrefabSetupTask.cs','Assets/FarmingIsland/Scripts/Editor/HudHoverPrefabSetupTask.cs']:
 p=Path(name);s=p.read_text(encoding='utf-8-sig');old='''            Configure(area.gameObject,targets,area as RectTransform);
            configured.Add''';new='''            // These visuals are read-only. The authored click area owns the
            // raycast so hovering over the level label or XP bar reaches it too.
            foreach(Graphic graphic in experience.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic.transform == area;
            Configure(area.gameObject,targets,area as RectTransform);
            configured.Add''';assert s.count(old)==1;p.write_text(s.replace(old,new),encoding='utf-8')
