from pathlib import Path
for name in ['tmp/ReceiptAuditValidationTask.cs','Assets/FarmingIsland/Scripts/Editor/ReceiptAuditValidationTask.cs']:
    p=Path(name);s=p.read_text(encoding='utf-8-sig')
    s=s.replace('GP_Settings original=GP_Settings.instance;','GP_Settings original=GP_Settings.instance;\n        var originalLogger=GamePush.ConsoleController.GP_ConsoleController.Instance;\n        float previousTimeScale=Time.timeScale;bool previousAudioPause=AudioListener.pause;')
    s=s.replace('go.hideFlags=HideFlags.HideAndDontSave;','go.hideFlags=HideFlags.HideAndDontSave;\n            GamePush.ConsoleController.GP_ConsoleController.Instance=go.AddComponent<GamePush.ConsoleController.GP_ConsoleController>();')
    s=s.replace('GP_Settings.instance=original;','GP_Settings.instance=original;\n            GamePush.ConsoleController.GP_ConsoleController.Instance=originalLogger;\n            Time.timeScale=previousTimeScale;AudioListener.pause=previousAudioPause;')
    p.write_text(s,encoding='utf-8')
