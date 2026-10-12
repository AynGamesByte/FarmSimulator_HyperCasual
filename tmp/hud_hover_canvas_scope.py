from pathlib import Path
for name in ['tmp/HudHoverPrefabSetupTask.cs','Assets/FarmingIsland/Scripts/Editor/HudHoverPrefabSetupTask.cs']:
 p=Path(name);s=p.read_text(encoding='utf-8-sig');s=s.replace('''            foreach(Transform child in content)
            {
                Button button=child.GetComponent<Button>();
                if(button==null)continue;
                Configure(button.gameObject,new[]{child as RectTransform},null);
                configured.Add(child.name);
            }''','''            foreach(Transform hudRoot in new[]{content,content.parent})
            {
                foreach(Transform child in hudRoot)
                {
                    Button button=child.GetComponent<Button>();
                    if(button==null)continue;
                    Configure(button.gameObject,new[]{child as RectTransform},null);
                    configured.Add(child.name);
                }
            }''')
 p.write_text(s,encoding='utf-8')
