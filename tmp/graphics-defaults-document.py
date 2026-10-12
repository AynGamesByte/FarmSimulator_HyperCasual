from pathlib import Path
p=Path('Assets/FarmingIsland/Scripts/Data/SaveManager.cs')
s=p.read_text(encoding='utf-8-sig')
s=s.replace('// Pre-release profiles without this marker adopt device defaults;\n            // the user explicitly allowed resetting their old graphics preferences.','// Legacy pre-release settings have no manual-choice marker; use device defaults.')
p.write_text(s,encoding='utf-8-sig')
p=Path('.agent/SAVE_REFACTOR.md')
s=p.read_text(encoding='utf-8-sig')
s=s.replace('качество графики, render scale, тени, вибрация |','качество графики, render scale, тени, отметка ручного выбора графики, вибрация |')
old='Настройки старых v7 сохранений получают значения по умолчанию, поскольку раньше они не были частью облачного GameData. Старые PlayerPrefs настроек не импортируются.'
new='Настройки старых v7 сохранений получают значения по умолчанию, поскольку раньше они не были частью облачного GameData. Старые PlayerPrefs настроек не импортируются. По разрешению пользователя старые настройки графики без отметки ручного выбора переходят в автоматический режим; остальной игровой прогресс сохраняется.'
assert old in s
s=s.replace(old,new)
section='''### Графика по устройству и ручной выбор

После загрузки GameData и готовности GamePush автоматический пресет выбирается через реальный `GP_Device.IsMobile()` установленного Unity SDK. До готовности SDK определение устройства не вызывается.

| Устройство GamePush | Пресет | Render scale | MSAA | HDR | Тени | Карта / дистанция / каскады |
| --- | --- | ---: | ---: | --- | --- | --- |
| Мобильное | High | 0,9 | 2× | Выключен | Hard | 1024 / 40 / 2 |
| ПК | Ultra | 1,0 | 4× | Включён | Soft | 2048 / 60 / 3 |

Ambient Occlusion включён в обоих пресетах; LOD bias — 1,0 и 1,25 соответственно. Это параметры настоящего URP asset, назначенного и GraphicsManager, и текущим Graphics/Quality Settings, а не только название выбранной кнопки. Поддержка и фактический результат на конкретном GPU/браузере здесь не измерялись.

`GameData.Settings.GraphicsChangedByPlayer` становится true при ручном выборе пресета, render scale или теней. Тогда следующие запуски, включая другое устройство, восстанавливают сохранённый выбор. Пока отметка false, каждый запуск выбирает пресет для текущего устройства. Изменение автоматического пресета помечает данные dirty и использует общий автосейв, без отдельного Sync.

Старые v7/v8 без этой отметки переходят на автоматический выбор, как разрешено пользователем для игры до релиза. Сохранения с отметкой true сохраняют ручные параметры. Версия GameData остаётся v8. В Unity Editor устройство определяется настройкой `IsMobile` эмулятора GamePush, а не ОС компьютера. Для диагностики добавлено сообщение `[Graphics] Applied` с источником выбора, пресетом, render scale и тенями.

'''
assert '### Графика по устройству и ручной выбор' not in s
s=s.replace('## 4. Как проходит загрузка',section+'## 4. Как проходит загрузка')
s=s.replace('Измерены ранее полученные Editor JSON; облачный sandbox-профиль не выгружался.','Измерены ранее полученные Editor JSON до добавления GraphicsChangedByPlayer; облачный sandbox-профиль не выгружался. Размеры ниже исторические: новая отметка добавляет небольшое поле к JSON, свежий полный снимок после этой правки не измерялся.')
validation='При правке графики Unity Editor скомпилировала скрипты; пройдено **19 изолированных проверок Edit Mode** с реальным установленным SDK и его эмулятором устройств: ожидание SDK, High/Ultra и реальные параметры тестового URP asset, ручной выбор и JSON-загрузка, смена устройства, custom render scale/тени, возврат мягких теней Ultra, fallback настроек, переход старых профилей и отказ повреждённой отметки. Реальные игровые assets и сетевой профиль не менялись. Исходник и результаты — `tmp/GraphicsDefaultsValidationTask.cs` и `tmp/graphics-defaults-validation.txt`; временный Editor asset удалён. Браузерное определение устройства и итоговая картинка не проверены.\n\n'
s=s.replace('WebGL/IL2CPP сборки и браузерного выполнения новой версии не было.',validation+'WebGL/IL2CPP сборки и браузерного выполнения новой версии не было.')
s=s.replace('Общие проверки игры не возобновлялись; результаты точечных платёжных проверок указаны отдельно ниже.','Общие проверки игры не возобновлялись; результаты точечных проверок платежей и графики указаны отдельно ниже.')
p.write_text(s,encoding='utf-8')
p=Path('.agent/STATE.md')
s=p.read_text(encoding='utf-8-sig')
start=s.index('# Relevant Files')
s='# Goal\nDevice graphics defaults completed: GamePush mobile High, desktop Ultra, saved manual choice retained. Legacy pre-release graphics without marker reset to automatic with user permission.\n\n'+s[start:]
s=s.replace('# Relevant Files\n','# Relevant Files\nCore/GraphicsManager.cs; Data/GameData.cs and SaveManager.cs; UI/SettingsWindow.cs; Settings/UniversalRenderPipelineAsset.asset (inspected only). Graphics validation source/evidence in tmp/GraphicsDefaultsValidationTask.cs and tmp/graphics-defaults-validation.txt.\n')
s=s.replace('# Completed\n','# Completed\nGraphics now wait for data/SDK, use installed GP_Device.IsMobile(), and apply actual presets to the assigned URP asset. Manual preset/scale/shadows set persisted GraphicsChangedByPlayer=true, retained across devices. Without marker legacy settings become automatic; all other progress preserved. Settings fallback stores complete preset. Ultra shadows toggle returns Soft. Native Unity compilation and19 isolated assertions passed with SDK device emulator and ephemeral URP asset; no real browser/GPU. Temporary Editor helper removed, source/results retained in tmp.\n')
s=s.replace('# Next\n','# Next\nUser browser check of High on mobile and Ultra on desktop for automatic profiles, persisted manual choices after restart/device switch, and [Graphics] diagnostic logs.\n')
p.write_text(s,encoding='utf-8')
