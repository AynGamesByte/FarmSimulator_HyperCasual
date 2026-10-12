from pathlib import Path
for name in ['tmp/ReceiptAuditValidationTask.cs','Assets/FarmingIsland/Scripts/Editor/ReceiptAuditValidationTask.cs']:
    p=Path(name);s=p.read_text(encoding='utf-8-sig');s=s.replace('            if(!dirty)EditorSceneManager.MarkSceneClean(scene);','            if(!dirty)typeof(EditorSceneManager).GetMethod("ClearSceneDirtiness",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)?.Invoke(null,new object[]{scene});');p.write_text(s,encoding='utf-8')
