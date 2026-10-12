from pathlib import Path
evidence=Path('tmp/backend-language-hud-validation.txt').read_text(encoding='utf-8')
assert evidence.startswith('PASS: 33 checks'),evidence[:200]
p=Path('.agent/SAVE_REFACTOR.md')
raw=p.read_bytes();s=raw.decode('utf-8-sig').replace('\r\n','\n')
s=s.replace('таймер 15 секунд','таймер с интервалом из GamePush (по умолчанию 30 секунд)')
s=s.replace('отсчёт первого 15-секундного тика','отсчёт первого тика автосейва с настроенным интервалом (по умолчанию 30 секунд)')
s=s.replace('**15 секунд**','**30 секунд** (резервный интервал переменной §autosave_interval_seconds§)')
s=s.replace('В обычной непрерывной работе это примерно **четыре периодических Sync в минуту**.', 'При интервале 30 секунд в обычной непрерывной работе это примерно **два периодических Sync в минуту**. При другом интервале T ориентир — 60/T, если прогресс постоянно изменяется.')
s=s.replace('из обычного 15-секундного автосейва', 'из обычного периодического автосейва')
needle='### Важные операции — SaveNow'
assert s.count(needle)==1
s=s.replace(needle,'''В панели GamePush нужно добавить игровую переменную §autosave_interval_seconds§, тип **number**, целое значение **30**. Уже включённую загрузку переменных на старте оставить включённой. Код также принимает числовую строку, например §"30"§, через установленный §GP_Variables.GetInt§.

SaveManager читает §GP_Variables.Has§ / §GetInt§ при готовности игры. При отсутствии переменной, нуле, отрицательном или нечисловом значении остаётся 30 секунд. После §GP_Variables.OnFetchSuccess§ интервал перечитывается: изменение переносит следующий тик на новый интервал от текущего момента; повторная загрузка того же значения не откладывает тик. Собственного Fetch, опроса переменной каждый кадр и дополнительного таймера нет. Если панель изменилась во время уже открытой игры, новое значение применяется после перезапуска или следующей загрузки переменных самим SDK. В важных сохранениях и платёжных подтверждениях эта переменная не участвует. Панель агентом не изменялась.

'''+needle)
needle='### Графика по устройству и ручной выбор'
assert s.count(needle)==1
s=s.replace(needle,'''### Язык через GamePush

Источник языка при запуске — §GP_Language.CurrentISO()§ после готовности SDK: §ru§ означает русский, любое другое значение — английский. До готовности SDK используется английский. Сохранённый §Settings.Language§ отражает этот выбор и больше не перекрывает язык GamePush при перезапуске или загрузке профиля. Изменение языка SDK обновляет интерфейс; существующие ручные переключатели русского/английского сохраняют работу через §GP_Language.Change§.

'''+needle)
needle='## 10. Что удалено и что оставлено'
assert s.count(needle)==1
s=s.replace(needle,'''После возврата к 30 секундам и добавления удалённой настройки Unity скомпилировала изменённые скрипты. Выполнены **33 изолированных проверки Edit Mode**: скрытие/возврат кнопок по готовности SDK и разрешению backend, отдельный запрет чата, недоступный лидерборд без публикации, правое выравнивание трёх/четырёх/пяти кнопок, сохранение порядка из RectTransform overrides Level01, восстановление HUD, английский поверх старого сохранённого русского, русский/турецкий/неизвестный язык SDK, события смены языка и ручные переключатели, 30 секунд по умолчанию и перенос единственного таймера при изменении интервала. Сцену и пользовательские настройки Inspector эти проверки не сохраняли. Доказательства: §tmp/BackendLanguageHudTask.cs§, §tmp/backend-language-hud-validation.txt§.

Отдельно в Node выполнены пять проверок настоящего CustomGetValue установленного SDK с подставленными флагами платформы и восемь проверок Variables-моста с подставленными number/string/ошибочными значениями и моделированием преобразования i32. Это проверка клиентского моста, не выполнение WebGL/Wasm и не обращение к GamePush. Результаты: §tmp/backend-sdk-bridge-validation.txt§, §tmp/autosave-variable-bridge-validation.txt§. WebGL-сборка и браузерная проверка этих изменений не выполнялись.

### Кнопки функций, требующих backend

Установлен GamePush Unity plugin 1.8.1. Отдельного §GP_Platform.IsBackendAllowed§ в нём нет; после готовности SDK используется его штатный §GP_Custom.Value("gp.platform.isBackendAllowed")§. Для чата дополнительно читается §gp.platform.isChatAvailable§ и проверяется §GP_Channels.IsMainChatEnabled§. До готовности или при запрете backend чат и лидерборд скрыты; прямые вызовы leaderboard/chat/achievements также защищены проверкой. Достижения GamePush блокируются, игровые задания и награды продолжают работать.

В UIManager prefab назначены пять существующих RectTransform. UIManager один раз запоминает их позиции с учётом настроек сцены и при изменении видимости размещает оставшиеся кнопки в крайних правых слотах с прежними расстояниями и порядком. Иерархия и GUID не менялись; новые UI-объекты и обновление раскладки каждый кадр не добавлены. После временного скрытия HUD ограничения функций и раскладка сохраняются.

'''+needle)
s=s.replace('[публикация на площадках](https://docs.gamepush.com/ru/tutorials/publishing-the-game-on-platforms-guide/).','[публикация на площадках](https://docs.gamepush.com/ru/tutorials/publishing-the-game-on-platforms-guide/), [язык](https://docs.gamepush.com/ru/docs/get-start/common-features/#язык), [игровые переменные](https://docs.gamepush.com/ru/docs/game-variables/), [площадки](https://docs.gamepush.com/ru/docs/platforms/).')
s=s.replace('§',chr(96))
p.write_bytes((b'\xef\xbb\xbf' if raw.startswith(b'\xef\xbb\xbf') else b'')+s.encode('utf-8'))
Path('.agent/STATE.md').write_text('''# Goal
Current requests complete: backend capability visibility with right-packed HUD; SDK language ru => Russian, otherwise English; autosave configured through GamePush with 30-second fallback. Browser verification remains with user.

# Relevant Files
Data/SaveManager.cs; Integrations/GamePush/GamePushService.cs, GamePushChatButton.cs, GamePushLeaderboardButton.cs; UI/Core/UIManager.cs; Localization/LocalizationManager.cs; Prefabs/UI/UIManager.prefab.
Installed plugin Modules/GP_Custom, GP_Platform, GP_Language, GP_Variables.cs and JS/_gpUnity.jspre/gamepushProvider.jslib inspected only.
.agent/SAVE_REFACTOR.md. Evidence tmp/BackendLanguageHudTask.cs, backend-language-hud-validation.txt; backend-sdk-bridge-validation.js/.txt; autosave-variable-bridge-validation.js/.txt. Backups tmp/backend-visibility-before and tmp/backend-language-before.

# Established Facts
GamePush Unity plugin1.8.1 has no typed IsBackendAllowed/IsChatAvailable wrapper. GP_Custom.Value reads paths relative to GamePushUnityInner, including gp.platform.isBackendAllowed/isChatAvailable. Actual installed JS bridge verified in Node with fake flags.
SaveManager has one dirty-only Unity timer, preferred Sync(false), version-bound acknowledgements; no normal extra Load or own WebGL persistence. Preferred points to GamePush Cloud per user. v7 gameplay compatible with v8.
Variables preload enabled in user's panel. GetInt accepts number/numeric string through native bridge. MCP provides docs only; panel unchanged.
Level01 UIManager base prefab GUID35ef21b59712adb4bb066d5ba6c2c348. Scene X overrides: Inventory -830, Rewards -670, Settings -510; Chat -350 and LeaderBoard -190. Existing hierarchy retained.
User v9 logs confirmed preferred/CLOUD Sync, JSON11664B and stored currency; startup0 HUD race was fixed with existing currency events in IslandManager.LoadGameData.
Receipt fields lack guaranteed unique transaction ID. SHA256 ReceiptKey is a fingerprint, not absolute exactly-once protection.

# Decisions
autosave_interval_seconds: type number, positive integer seconds, default30. Read at gameplay readiness and Variables.OnFetchSuccess. Only changed interval reschedules existing timer. No extra Fetch/per-frame SDK reads/save on config change.
Keep important saves at0.2s batching, including merchant sale and construction with paid kits/nets; payment boundary/delivery/cleanup independent of interval.
SDK language overrides Settings.Language on startup/load; settings mirrors choice. Manual selectors retain GP_Language.Change.
Hidden buttons retain Ready subscription; chat also respects platform/global chat availability. UIManager places visible buttons into original rightmost slots, retains scene order and hover. No new UI hierarchy or per-frame layout.
Keep payment safeguards: fresh receipt Fetch+acknowledged empty journal before checkout, acknowledged granted snapshot before Consume, lock through cleanup, ambiguous/multiple receipts blocked. Usually3 own Syncs new checkout;2 recovery.
No commits/pushes/branches, SDK/panel changes, subagents, WebGL build or broad QA. Preserve user/Editor changes.

# Completed
Unity compilation passed.33 isolated Edit Mode checks passed: backend buttons, HUD3/4/5 layout and actual Level01 overrides, HUD restore, SDK English over saved Russian, ru/tr/unknown languages/events/manual selectors, default30 and one-timer rescheduling.
Node tested5 platform combinations through real CustomGetValue and8 number/string/invalid values through real Variables JS bridge. i32 conversion simulated; no server/Wasm.
Prefab task delta only6 reference lines versus task backup; pre-existing/concurrent Editor serialization differences preserved. Temporary Editor helper removed after checks; evidence in tmp.
SAVE_REFACTOR updated with variable/default30 and language/backend behavior.
Prior isolated checks:35 sale/construction,8 currency startup,19 graphics,26 payment,28 original save. No real IAP/network tests.

# Next
User adds autosave_interval_seconds=30 to GamePush panel, rebuilds, checks browser interval log/dirty saves/important sale+construction, backend3/5-button row and ru/en/unsupported language after reload.
User verifies payment interruptions/recovery, network errors, old cloud progress, account/tab/device changes and leaderboard.

# Issues
No latest WebGL/IL2CPP build, browser visual or real network/IAP execution. Node fixtures test client bridge only.
Mining lag not profiled; maximum-world save growth not measured. Receipt uniqueness limitation remains documented.
''',encoding='utf-8')
print('Report/state updated. '+evidence.splitlines()[0])
