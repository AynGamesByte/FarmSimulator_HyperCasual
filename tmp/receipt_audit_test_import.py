from pathlib import Path
for name in ['tmp/ReceiptAuditValidationTask.cs','Assets/FarmingIsland/Scripts/Editor/ReceiptAuditValidationTask.cs']:
    p=Path(name);s=p.read_text(encoding='utf-8-sig');s=s.replace('using UnityEditor;','using UnityEditor;\nusing UnityEditor.SceneManagement;');p.write_text(s,encoding='utf-8')
