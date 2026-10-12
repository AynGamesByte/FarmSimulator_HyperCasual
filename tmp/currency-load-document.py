from pathlib import Path
p=Path('.agent/SAVE_REFACTOR.md')
s=p.read_text(encoding='utf-8-sig')
anchor='## 10. Что удалено и что оставлено'
assert s.count(anchor)==1
section='''### Предоставленные браузерные логи v9 и исправление баланса HUD

В логах пользователя от 12.10.2026 загружен существующий progress: `[Save] Loaded: Loaded`, 11 664 байта. Это ожидаемо: рефакторинг сохранил совместимость старого облачного GameData и не сбрасывал профиль. Новая сборка и удаление собственных локальных файлов не очищают данные GamePush. Автоматический переход старой графики на новый пресет не сбрасывает игровой прогресс.

В этих логах два наших Sync по потере фокуса завершились с `success=True, dirty=False`; SDK указал `storage=preferred, progressSaveFormat=CLOUD`. JSON отправок — 11 664 и 11 663 байта; сериализация — 0,9 и 0,2 мс; ожидание ответа — 451 и 856 мс. Это наблюдение браузерного запуска пользователя, не самостоятельный полный тест WebGL. Содержимое JSON и конкретные значения Coin в логах отсутствуют, поэтому сами эти записи не доказывают отсутствие потери каждой игровой секции.

`AutoSync ... disable attempt: not active` появился из-за защитных вызовов DisableAutoSync для неактивных таймеров. Сообщения не помешали двум последующим успешным Sync. Автосейв Unity по-прежнему независим от выключенного SDK AutoSync. Код SDK и настройки панели при разборе не менялись.

Уточнённый симптом: после запуска HUD показывал 0, а после продажи примерно на 100 монет отображал 7,1k. Причина подтверждена в коде и изолированном Editor запуске: CoinDisplay/DiamondDisplay успевали прочитать нулевой баланс до асинхронного восстановления IslandManager.data, а LoadGameData не уведомлял уже подписанные счётчики. После продажи событие показывало полный актуальный баланс.

В `IslandManager.LoadGameData` добавлены уведомления OnCoinChanged и OnDiamondsChanged после восстановления данных. Они обновляют HUD, не меняют валюту и не помечают данные dirty. Coin и Diamonds остаются внутри GameData JSON поля progress; отдельные одноимённые поля в панели для их сохранения не требуются.

До исправления воспроизведены нулевые счётчики при реально загруженных 7000 монетах и 58 алмазах. После исправления пройдены **8 изолированных проверок Edit Mode**: ранний HUD, восстановление существующего JSON, немедленное отображение обеих валют без продажи, отсутствие дополнительного dirty, обычное обновление при продаже, поздний запуск HUD и новая игра. Unity скомпилировала исправление. Исходник и результаты — `tmp/CurrencyLoadValidationTask.cs`, `tmp/currency-load-before.txt`, `tmp/currency-load-validation.txt`; временный Editor asset удалён. Новая правка HUD ещё не проверена в браузере.

'''
s=s.replace('WebGL/IL2CPP сборки и браузерного выполнения новой версии не было.','На этапе предыдущих проверок WebGL/IL2CPP сборки и браузерного выполнения новой версии не было. Позднее пользователь предоставил логи своего запуска v9; наблюдения и отдельная правка HUD описаны ниже.')
s=s.replace(anchor,section+anchor)
p.write_text(s,encoding='utf-8')
p=Path('.agent/STATE.md')
s=p.read_text(encoding='utf-8-sig')
start=s.index('# Relevant Files')
s='# Goal\nBrowser log diagnosis and startup currency HUD fix completed. Old cloud progress remains compatible; no profile reset. User browser confirmation of the new HUD fix remains.\n\n'+s[start:]
s=s.replace('# Relevant Files\n','# Relevant Files\nIsland/IslandManager.cs (LoadGameData notifications); UI/HUD/CoinDisplay.cs and DiamondDisplay.cs (inspected). Evidence: tmp/CurrencyLoadValidationTask.cs, currency-load-before.txt, currency-load-validation.txt. User v9 console attachments show successful preferred/CLOUD Syncs.\n')
s=s.replace('# Established Facts\n','# Established Facts\nUser v9 browser logs: existing profile Loaded, JSON11664B; two focus-lost Syncs acknowledged success=True/dirty=False and preferred/CLOUD. JSON11664/11663B, serialization0.9/0.2ms, elapsed451/856ms. DisableAutoSync not-active logs are defensive calls against inactive SDK timers; these did not prevent those Syncs. User initially saw HUD0, then7100 after sale100; stored balance was present.\n')
s=s.replace('# Completed\n','# Completed\nStartup HUD race reproduced before fix: currency displays subscribed/read0 before IslandManager.data restoration, then displayed full balance after sale. LoadGameData now invokes existing coin/diamond change events after restoration, without mutation/dirty. Unity compilation and8 isolated assertions passed: existing/new data, early/late HUD, normal sale updates, no extra save. Temporary helper removed, evidence in tmp.\n')
s=s.replace('# Next\n','# Next\nUser browser check after rebuilding: stored coins/diamonds display immediately before any sale. No progress reset requested/performed.\n')
s=s.replace('No WebGL/IL2CPP compilation or real browser/network/IAP/device/tab verification.','Agent did not perform WebGL/IL2CPP build or browser/network/IAP/device/tab verification. User v9 console logs provide limited cloud Sync and desktop Ultra evidence; new startup HUD fix is Editor-tested only.')
p.write_text(s,encoding='utf-8')
