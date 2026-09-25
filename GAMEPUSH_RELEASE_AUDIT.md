# GamePush release audit

Дата проверки: 25 сентября 2026 года.

## Цель и границы проверки

Этот документ сопоставляет текущую реализацию проекта с актуальной официальной документацией и checklist GamePush. Он предназначен для последующей нарезки задач перед публикацией.

Проверено статически:

- интеграция GamePush в Unity;
- fullscreen/interstitial и rewarded-реклама;
- payments/IAP;
- cloud saves;
- язык, звук, пауза и жизненный цикл игры;
- WebGL template и часть Player Settings;
- общие и платформенные требования к публикации.

Не проверено фактическим запуском:

- GamePush dashboard и настройки конкретных площадок;
- production WebGL build на хостинге;
- реальные рекламные и платёжные sandbox-сценарии;
- браузеры, телефоны, разрешения, FPS и время загрузки;
- фактический размер cloud save и итогового ZIP.

Поэтому пункты с пометкой `Панель/ручная проверка` нельзя закрыть только изменением кода.

## Приоритеты

- **P0** — способно заблокировать модерацию, нарушить рекламные правила или сломать монетизацию/прогресс.
- **P1** — исправить до широкой публикации на заявленных площадках.
- **P2** — желательное усиление надёжности и совместимости.
- **P3** — опциональная возможность или улучшение монетизации.

## Краткий итог

Базовая интеграция уже в хорошем состоянии: `GameReady`, gameplay lifecycle, GamePush Sounds, централизованные capability checks, скрытие недоступных rewarded/IAP-вариантов, transactional consumable IAP и checkpoint/autosave реализованы. Основные риски сейчас находятся не в отсутствии SDK, а в reason-based pause, cloud multi-session и в ещё не подтверждённых настройках dashboard/production build.

Самые важные действия перед релизом:

1. Переделать точки показа fullscreen-рекламы и поднять минимальный интервал с 120 до 180 секунд.
2. Проверить `GameplayStart/GameplayStop` и GamePush Sounds в hosted build.
3. Сделать pause state устойчивым к нескольким одновременным причинам паузы.
4. Прогнать реальный release build через GamePush draft hosting и platform sandboxes.
5. Заполнить и проверить dashboard: save field/storage, товары, callbacks, достижения, ориентацию, материалы и ограничения площадок.

## Уже соответствует требованиям или близко к этому

### Инициализация и capabilities

- `GameReady` вызывается вручную один раз после готовности сцены/UI, а SDK autocall выключен. Это правильная схема для площадок, которым нужен явный сигнал готовности.
- Поддержка fullscreen, rewarded и payments определяется через официальные методы `GP_Ads`/`GP_Payments`, без собственного списка площадок.
- Недоступные rewarded-блоки скрываются целиком, а не остаются disabled.
- При недоступных payments premium-предложения заранее превращаются в diamond offers с отдельными ценами.

Основной файл: `Assets/FarmingIsland/Scripts/Integrations/GamePush/GamePushService.cs`.

### Rewarded и IAP

- Reward выдаётся из reward callback, а не просто по закрытию рекламы.
- Adblock/no-fill не блокирует обычный способ продолжить игру.
- Кнопки бесплатного улучшения склада/работника содержат video-ad icon. Вариант получения за рекламу визуально отмечен.
- Consumable IAP имеет pending/recovery flow, а permanent entitlement восстанавливается из списка покупок.
- Цена и валюта IAP берутся из каталога GamePush, а не прошиваются в UI.

### Сохранение

- Есть 30-секундный autosave и немедленные checkpoints для важных действий.
- Cloud save синхронизируется через GamePush; предусмотрена работа без доступного SDK и локальная WebGL-синхронизация.
- Конфликт local/cloud больше не решается только по локальным часам устройства.

### Язык, tutorial и WebGL shell

- На чистом WebGL-запуске язык берётся из `GP_Language.Current()`; есть RU и EN.
- Есть последовательное обучение основным действиям.
- WebGL template занимает viewport, блокирует browser context menu, selection/long tap и прокрутку страницы.
- Есть loader/progress UI.
- В игре есть отдельные настройки музыки и звуков.

### Debug UI

- `TESTING_1M_COINS_REMOVE` в основном `UIManager.prefab` выключен.
- `RewardTestPanel` активен в prefab, но `RewardPresentationTester.Awake()` выключает весь panel в обычном non-development player build.
- Следовательно, production build защищён, но публиковать Development Build нельзя. `UIManager 1.prefab` всё ещё содержит активную тестовую кнопку; сериализованных ссылок на его GUID не найдено, поэтому его стоит удалить отдельной cleanup-задачей после контрольной проверки в Unity.

## Найденные несоответствия и риски

### P0. Fullscreen-реклама показывается слишком часто и в небезопасной точке

> **Статус кода: исправлено 25 сентября 2026 года.** Осталась hosted-проверка GamePush countdown overlay и рекламных callbacks.

**Текущее состояние**

- Production minimum interval и отдельный cooldown после rewarded равны `180` секундам.
- Таймер запускается только после завершения фиксированной tutorial-цепочки и лишь помечает рекламу готовой.
- Единственная текущая safe point — успешное выполнение обычного заказа.
- Закрытие произвольного окна, включая rewarded-capable окна, больше не связано с fullscreen-рекламой.
- Timer fullscreen не запускается без официального GamePush countdown overlay.

**Почему это проблема**

- GamePush checklist ограничивает частоту рекламных показов: не чаще одного раза в три минуты.
- Timer/fullscreen ads требуют предупреждение минимум за пять секунд.
- Fullscreen не должен прерывать активный gameplay.
- Показ рекламы во время навигации запрещён на VK и в документации назван плохой практикой в целом.
- На CrazyGames fullscreen и rewarded нельзя смешивать в одном экране/flow. Сейчас закрытие окна, где игрок отказался от rewarded-варианта, может считаться «ближайшим закрытием UI» и вызвать fullscreen.
- Не рекомендуется показывать рекламу сразу после запуска; первая безопасная точка — после обучения или осмысленного игрового этапа.

**Что осталось проверить**

- В dashboard включён официальный countdown и его предупреждение длится не менее пяти секунд.
- Реальные callbacks успешного, отменённого и недоступного fullscreen корректно сохраняют cooldown/pending state.
- Safe point после заказа не конфликтует с platform overlay и reward animation.
- Для площадок без fullscreen нет ошибок и log spam.

**Готово когда**

- Между любыми рекламными показами проходит не менее 180 секунд.
- Во время tutorial, активного действия и навигации fullscreen не появляется.
- Закрытие Production/Silo/reward-choice и других rewarded-capable окон не вызывает fullscreen.
- Timer flow даёт не менее пяти секунд предупреждения.
- Сценарии проверены отдельно на целевых площадках.

### P0. Нет полного приёмочного прогона production WebGL через GamePush

**Текущее состояние**

- В Player Settings включён Gzip, выключен decompression fallback, включён data caching.
- GamePush Hosting поддерживает Gzip/Brotli и CDN, поэтому такая схема допустима при корректном upload/headers.
- Старый BuildReport показывал большой development build; это не доказывает размер и время загрузки текущего release build.

**Что проверить**

- Release, не Development Build.
- ZIP меньше лимита GamePush, `index.html` находится в корне архива.
- Холодная загрузка укладывается в целевые 30 секунд на среднем интернете.
- Правильные MIME/Content-Encoding для `.wasm`, data и framework.
- После повторной публикации не остаются закэшированные несовместимые файлы прошлой версии.
- Cold/warm load, incognito, adblock, закрытие/возврат вкладки.
- Chrome, Firefox, Safari, Opera и Yandex Browser; desktop и mobile.

**Готово когда**

- В GamePush draft hosting загружен production ZIP и пройден smoke checklist без console errors, битого cache и потери save.

### P0. Dashboard и platform products нельзя считать настроенными по данным репозитория

**Панель/ручная проверка**

- В Player Fields существует строковое поле `progress` достаточного размера.
- Для каждой площадки выбран корректный storage mode.
- Для CrazyGames декларация storage совпадает с реальным использованием GamePush/cloud storage.
- Все IAP products имеют уникальные теги, названия, описания, иконки, цены и platform IDs.
- Для VK/Yandex/других платёжных платформ заполнены callback URL, webhook/secret/offer settings, если они требуются выбранной площадкой.
- Все achievements имеют названия, описания, иконки и platform mappings.
- Настроены leaderboard и score field.
- Включён countdown before fullscreen ads для timer-сценария.
- Выбраны поддерживаемые устройства и landscape orientation.
- Тестовые аккаунты/покупатели настроены до sandbox-проверки.

**Готово когда**

- Каждый заявленный портал пройден отдельным sandbox checklist: login, save, reload, ad no-fill/success, IAP success/cancel/interruption и восстановление покупки.

### P1. Не отправляется gameplay lifecycle

> **Статус кода: исправлено 25 сентября 2026 года.** Нужна проверка событий в portal debug/analytics.

`GamePushService` теперь централизованно отправляет `GP_Game.GameplayStart()` и `GP_Game.GameplayStop()` только при смене агрегированного состояния. Учитываются готовность активной сцены и игрока, потеря фокуса/пауза приложения, GamePush pause, реклама, payments, leaderboard/achievements/chat overlay и общие модальные игровые окна. Reload активной сцены сначала останавливает lifecycle и возобновляет его только после повторной готовности UI, игрока и данных.

Прямые вызовы SDK остались только в `GamePushService`; общий `WindowScaleAnimation` сообщает сервису лишь видимость blocking UI. Одновременно открытые окна учитываются независимо, поэтому закрытие вложенного окна не возобновляет gameplay, пока остаётся другое.

**Что осталось проверить**

- В portal debug/analytics нет duplicate start/stop.
- Сворачивание/возврат вкладки, реклама, checkout и social overlays дают ожидаемую последовательность событий.
- После cloud reload/scene reload gameplay возобновляется один раз и только после готовности новой сцены.

**Готово когда**

- В portal debug/analytics одна активная игровая сессия соответствует фактическому управлению игроком, без duplicate start/stop.

### P1. GamePush sound state не интегрирован

> **Статус кода: исправлено 25 сентября 2026 года.** Нужна hosted-проверка рекламы, вкладки и platform overlays.

`GamePushService` подписан на официальные `GP_Sounds` mute/unmute events и после каждого события заново читает authoritative-состояние `All`, `SFX` и `Music`. `AudioManager` применяет их как временные флаги поверх сохранённых пользовательских значений через существующие BGM/SFX mixer groups.

Platform mute не меняет `SFXVolume`, `BGMVolume`, enabled-флаги или `PlayerPrefs`: после unmute возвращаются актуальные настройки игрока. Три FishingSpot AudioSource в Bridge-префабах, ранее обходившие mixer, подключены к общей SFX-группе; все сериализованные AudioSource проекта теперь проходят через AudioMixer.

**Что осталось проверить**

- Fullscreen/rewarded mute и unmute в правильный момент.
- Сворачивание и возврат вкладки не меняют значения слайдеров.
- Внешний platform mute сохраняется после закрытия рекламы/overlay.
- Раздельные platform SFX/Music mute работают независимо.

**Готово когда**

- Звук синхронен с GamePush и настройками игрока во всех pause/ad/focus сценариях.

### P1. Пауза хранит только одну причину

`GamePushService` использует один `pausedByService` и один snapshot `Time.timeScale`/`AudioListener.pause`. Перекрывающиеся причины — tab pause, ad, payments/leaderboard/achievements overlay — могут закрыться в другом порядке и преждевременно возобновить игру.

**Что сделать**

- Перейти на reason-based pause/reference counting в существующем сервисе.
- Разделить причины `Platform`, `Ad`, `Payment`, `SocialOverlay`, `ManualMenu`.
- Восстанавливать time/audio только после снятия последней причины.
- Добавить простой Continue overlay после возврата на вкладку, если это требуется целевым portal checklist; реклама может закрываться без лишнего клика.

**Готово когда**

- Закрытие одного overlay не снимает чужую паузу, а возврат после minimize безопасен и предсказуем.

### P1. Rewarded failure после начатой попытки не всегда объясняется игроку

Недоступная на платформе функция правильно скрывается. Но если rewarded была доступна в момент показа, а затем завершилась с `success == false`, большинство UI только обновляет состояние. GamePush checklist просит сообщить об ошибке/no-fill после попытки просмотра.

**Что сделать**

- Централизованно различить:
  - capability отсутствует — UI полностью скрыт и молчит;
  - поддержка есть, но реклама временно недоступна/не загрузилась — после нажатия показать короткий локализованный toast;
  - пользователь закрыл рекламу — награду не выдавать, сообщение выбирать по фактическому callback semantics SDK.
- Сохранить идемпотентную выдачу только из reward callback.

**Готово когда**

- No-fill/error после нажатия понятен игроку, unsupported feature нигде не раскрывается.

### P1. Cloud save не обрабатывает открытие профиля в другой вкладке/на другом устройстве

GamePush имеет `GP_Player.OnConnect`: событие сообщает, что тот же profile открыт ещё где-то. В проекте обработчика нет. Два одновременно открытых клиента могут поочерёдно синхронизировать разные версии прогресса.

**Что сделать**

- Определить политику single-session: безопасно приостановить текущую игру, выполнить fetch/merge/reload либо попросить игрока обновить страницу.
- Не продолжать фоновые autosave в конфликтующий profile до разрешения ситуации.
- Измерить реальный JSON и gzip size; держать профиль существенно ниже лимита, ориентируясь на рекомендацию GamePush около 10 KB gzip.

**Готово когда**

- Сценарий две вкладки/два устройства не откатывает и не клонирует прогресс.

### P1. Release metadata остаётся техническим

В `ProjectSettings.asset` сейчас:

- `companyName: DefaultCompany`;
- `productName: FarmSimulator_HyperCasual`.

WebGL `<title>` берётся из `PRODUCT_NAME`, поэтому browser tab не совпадёт с нормальным названием игры в карточке площадки. GamePush checklist требует согласованное название вкладки/игры; GameDistribution требует английское название.

**Что сделать**

- Установить финальные company/product/version metadata.
- Проверить title в готовом build и совпадение с dashboard.
- Убрать технические названия из loader/error output.

**Готово когда**

- Browser tab, GamePush project и promo materials используют согласованное release name.

### P1. Mobile safe area применяется только к fishing UI

Только `FishingMinigameUI` явно использует `Screen.safeArea`. Верхние HUD-кнопки, валюты и часть окон могут попадать под notch/rounded corners. CSS template масштабирует canvas, но сам по себе не защищает Unity UI.

**Что сделать**

- Добавить один reusable safe-area container для HUD/root overlays.
- Проверить минимум 16:9, 18:9, 19.5:9, 4:3 и узкое desktop-окно.
- Убедиться, что текст не обрезается, кнопки доступны, изображения не деформируются.
- На Yandex проверить ограничение пропорций активной области; на Poki — 16:9 layout.

**Готово когда**

- Все критические HUD controls и close buttons видимы и нажимаемы на целевых desktop/mobile разрешениях.

### P1. Нужны platform-specific release profiles

Требования площадок различаются, и один универсальный build не всегда допустим:

- CoolMath/Playdia требуют убрать внешние ссылки, fullscreen button и online services вроде leaderboard/chat/profile.
- Playdia требует GamePush Sounds integration.
- GameDistribution требует rewarded ads.
- VK/OK запрещают pre-game ads.
- CrazyGames имеет отдельные ограничения на сочетание fullscreen/rewarded и декларацию storage.
- PlayDeck ожидает корректный `GameReady` — это уже реализовано.
- Yandex рекомендует sticky/banner, если layout позволяет.

**Что сделать**

- Составить список реально целевых площадок.
- Для каждой зафиксировать feature matrix в GamePush distribution settings.
- Использовать capability/configuration GamePush, не ручные `IsYandex`-ветки в gameplay code.
- Если площадка требует убрать целый online UI, делать distribution/build profile, а не оставлять неработающую кнопку.

**Готово когда**

- Для каждой площадки есть короткий acceptance checklist и игрок видит только разрешённые возможности.

### P1. Пассивная playtime-награда XP конфликтует с правилом VK Games

В `PlaytimeRewardConfig.asset` награда за 45 минут выдаёт 100 XP. GamePush checklist для VK Games требует начислять level/score/mission progress за активные действия игрока, а не за бонусы и подарки.

**Что сделать**

- Заменить 100 XP в playtime reward на валюту/предмет, не влияющий на level progression; либо подготовить отдельный platform config без passive XP.
- Проверить остальные login/gift/reward цепочки на прямую выдачу XP.

**Готово когда**

- На VK пассивные награды не повышают уровень/score и не закрывают миссии без активного действия.

### P1. Promo materials и юридические подтверждения требуют отдельной приёмки

**GamePush distribution checklist**

- Icon: 1024×1024, без текста.
- Cover: 1920×1080, с точным названием игры, без игрового UI.
- Не менее четырёх landscape screenshots 1280×720.
- Материалы не обрезаны, без rounded corners/белого фона, показывают реальный gameplay.
- Нет чужих известных персонажей, брендов и нелицензированного контента.

В репозитории есть third-party notices и CC0-лицензии для части контента, но статический код-аудит не подтверждает права на все Store assets, модели, шрифты, музыку и promo art.

**Готово когда**

- Есть папка/таблица доказательств лицензий и готовый комплект promo assets нужных размеров.

### P2. SDK GamePush отстаёт на одну minor-версию

- Проект: Unity plugin `1.8.1`.
- Последний найденный официальный release: `1.9.0` от 25 июня 2026 года.
- В `1.9.0` изменено поведение Player Fields: они больше не fetch-ятся автоматически.

**Рекомендация**

- Не обновлять SDK прямо перед релизом вслепую.
- Сделать отдельную изолированную задачу: backup, upgrade, compile, проверить initialization, language, ads, cloud fields, purchases и overlays.
- Если проект не использует произвольные Player Fields кроме собственного `progress` flow, всё равно подтвердить explicit fetch/sync behavior.

### P2. Allowed Origins не включён на уровне runtime-проверки

GamePush поддерживает защиту от запуска игры на неразрешённых доменах. Это снижает риск несанкционированного rehosting.

**Рекомендация**

- Заполнить Allowed Origins в dashboard для GamePush hosting и целевых площадок.
- При необходимости использовать `GP_System.IsAllowedOrigin()` для мягкой остановки boot flow на чужом origin.
- Сначала включить в draft и проверить все официальные preview/test domains, чтобы не заблокировать модерацию.

### P2. Нет production analytics events

В gameplay code не найдено `GP_Analytics`. CoolMath/Playdia отдельно запрашивают start/level events. Для бесконечного farming loop вместо искусственного «уровня» лучше выбрать реальные milestones.

**Рекомендация**

- Зафиксировать 5–8 событий: tutorial start/complete, first island unlock, kitchen build, order complete, first IAP/rewarded и progression milestone.
- Не отправлять события каждый frame/collect.
- Не собирать собственные персональные данные.

### P2. Daily time лучше окончательно перевести на server time

GamePush предоставляет серверное время, и проект уже использует его в save-conflict flow. Если daily login/quests остаются на часах устройства, перевод времени может менять доступность наград.

**Рекомендация**

- После готовности SDK использовать GP server time как основной источник daily boundary.
- Иметь безопасный offline fallback без повторной выдачи уже полученной награды.

### P2. WebGL template содержит потенциально неверный `workerUrl`

В template `workerUrl` указывает на `DATA_FILENAME`. Сейчас WebGL threads выключены, поэтому ветка не используется. Если threads когда-либо включат, URL worker должен генерироваться корректно шаблоном Unity.

**Рекомендация**

- Исправить/условно генерировать worker URL до включения WebGL threads.
- Заодно сохранить template в чистом UTF-8: русские комментарии сейчас отображаются mojibake, хотя runtime это не ломает.

### P3. Дополнительные возможности монетизации/retention

Это не блокеры:

- Sticky/banner на Yandex рекомендован GamePush, но сначала нужен безопасный reserved area, чтобы баннер не перекрывал HUD/gameplay.
- Reviews и Shortcut можно показывать только после проверки официальной availability и только после явного действия игрока.
- Не добавлять кнопки-заглушки на площадках, где функция отсутствует.

## Предлагаемый список задач

Ниже — компактная версия для переноса в tracker.

1. **P0 — Перенести fullscreen-рекламу в safe ad breaks — код готов, нужна hosted-проверка.** Интервал ≥180 секунд, первый показ после tutorial, countdown ≥5 секунд, запрет на navigation/rewarded-capable screens.
2. **P0 — Провести production WebGL hosting smoke-test.** Release ZIP, headers, cache, загрузка ≤30 секунд, браузеры/mobile/incognito/adblock.
3. **P0 — Завершить GamePush dashboard setup.** Save field/storage, products/callbacks/testers, achievements, leaderboard, orientation/devices, countdown.
4. **P1 — Проверить GameplayStart/GameplayStop на hosted build — код готов.** Состояние должно отражать фактическое управление игроком без duplicate start/stop.
5. **P1 — Проверить GP_Sounds на hosted build — код готов.** Platform mute не меняет пользовательские slider values и работает при ads/minimize/overlays.
6. **P1 — Сделать reason-based pause.** Несколько overlay/ads/focus причин не снимают паузу друг у друга.
7. **P1 — Обработать rewarded no-fill/error.** Unsupported скрыт, runtime failure после нажатия показывает локализованный toast.
8. **P1 — Обработать GP_Player.OnConnect.** Две вкладки/устройства не перетирают progress.
9. **P1 — Настроить release metadata.** Финальные company/product/version и совпадающий browser title.
10. **P1 — Адаптировать HUD к safe area и проверить разрешения.** Desktop/mobile и portal-specific aspect ratios.
11. **P1 — Составить platform release profiles.** Видимые функции и acceptance checklist для каждой выбранной площадки.
12. **P1 — Убрать passive XP из playtime rewards для VK.** Проверить остальные gift/login XP.
13. **P1 — Подготовить promo pack и реестр лицензий.** Icon, cover, screenshots, ownership proof.
14. **P1 — Провести IAP sandbox matrix.** Success/cancel/interruption/restart/consume/restore на каждой payment platform.
15. **P1 — Провести release-only debug UI check.** Не Development Build; test panel/кнопки не появляются после ToggleHUD и окон.
16. **P2 — Протестировать upgrade GamePush Unity plugin 1.8.1 → 1.9.0.** Отдельным изменением, без blind update.
17. **P2 — Настроить Allowed Origins.** С учётом всех preview/moderation domains.
18. **P2 — Добавить минимальные GP analytics milestones.** Только если нужны выбранным площадкам/аналитике.
19. **P2 — Перевести daily boundary на GP server time.** С offline fallback и one-time grant.
20. **P2 — Почистить WebGL template и неиспользуемые debug prefabs.** Worker URL, UTF-8 comments, `UIManager 1.prefab` после проверки references.
21. **P3 — Оценить Yandex sticky banner.** Только с зарезервированным местом и capability-driven UI.
22. **P3 — Оценить Reviews/Shortcut.** Показывать только доступные возможности после действия игрока.

## Рекомендуемый порядок выполнения

1. Выбрать окончательный список площадок.
2. Исправить ad placement/frequency, gameplay lifecycle, sound и pause.
3. Закрыть cloud multi-session и rewarded error UX.
4. Настроить dashboard и platform profiles.
5. Сделать production build и пройти технический smoke-test.
6. Пройти рекламу/IAP/save на каждой площадке.
7. Подготовить promo/licensing pack и отправлять на модерацию.

## Официальные источники

Основные страницы GamePush:

- [Distribution requirements](https://docs.gamepush.com/docs/distribution/)
- [Common features: language, server time, pause, GameReady, gameplay lifecycle](https://docs.gamepush.com/docs/get-start/common-features/)
- [Advertising](https://docs.gamepush.com/docs/advertising/)
- [Sounds](https://docs.gamepush.com/docs/sounds/)
- [Cloud saves](https://docs.gamepush.com/docs/player/cloud-saves/)
- [Player manager and OnConnect](https://docs.gamepush.com/docs/player/player-manager/)
- [Payments](https://docs.gamepush.com/docs/purchases/payments/)
- [Platform payments setup](https://docs.gamepush.com/docs/purchases/platforms-setup/)
- [GamePush hosting](https://docs.gamepush.com/docs/hosting/)
- [Project settings](https://docs.gamepush.com/docs/get-start/project-settings/)
- [Allowed Origins](https://docs.gamepush.com/docs/get-start/allowed-origins/)
- [Debugging](https://docs.gamepush.com/docs/debugging/)
- [Analytics](https://docs.gamepush.com/docs/analytics/)
- [Reviews](https://docs.gamepush.com/docs/application/reviews/)
- [Shortcut](https://docs.gamepush.com/docs/application/shortcut/)

Публикационные tutorial/checklist:

- [Adding GamePush plugin to Unity](https://docs.gamepush.com/tutorials/adding-plugin-to-a-unity-project/)
- [Game testing checklist](https://docs.gamepush.com/tutorials/game-testing-checklist/)
- [Publishing on platforms guide](https://docs.gamepush.com/tutorials/publishing-the-game-on-platforms-guide/)
- [GamePush Unity plugin 1.9.0 release](https://github.com/GamePushService/GamePush-Unity-plugin/releases/tag/v1.9.0)

Документация и release page были сверены 25 сентября 2026 года. Перед самой отправкой на модерацию стоит повторно открыть checklist выбранной площадки: требования порталов меняются чаще, чем gameplay code.
