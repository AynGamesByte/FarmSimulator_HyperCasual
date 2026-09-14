# Аудит Unity-проекта перед релизом

Проверка: 13–14 сентября 2026. Проект: `FarmSimulator_HyperCasual`. Исходная ревизия: `1f08aaf`. Unity: **6000.3.6f1** (`ProjectSettings/ProjectVersion.txt`).

> Аудит выполнен без исправлений. Автором аудита создан только этот документ; commit/push не выполнялись. Во время длительной проверки в рабочем дереве независимо появилась правка `Assets/FarmingIsland/Resources/VFX/ConstructionSiteMarker.prefab:5220`: scale 2.56 → 2. Она прочитана, но не изменена и не отменена. Источник этой параллельной правки не установлен.

**Вывод для релиза:** основные риски — сохранения WebGL, прерывание оплаченной выдачи, несобираемый склад мельницы, платформенный GameReady, большие UI-текстуры и автоматическое изменение контента Editor-генераторами. До проверки C-01/C-02 и закрытия подтверждённых функциональных High-проблем проект нельзя считать готовым к публикации. Массовый рефакторинг перед релизом принесёт больше риска, чем точечные исправления и измерения.

## Методика и границы проверки

Проведены общая инвентаризация файлов, статические проверки исходников, сериализованных сцен/префабов/ScriptableObjects, GUID-ссылок, импортёров, пакетов, настроек, WebGL-шаблона и моста GamePush. Основные игровые системы и подозрительные пути разобраны углублённо с проверкой вызывающего кода и конфигурации. Это аудит всего состава проекта с приоритетной глубиной по runtime, а не утверждение о формальном доказательстве корректности каждой строки сторонних библиотек. Статическая достижимость ассета не равна использованию в кадре, а отсутствие GUID-ссылки на C# не означает неиспользуемый код: есть `RuntimeInitializeOnLoadMethod`, `AddComponent`, `Resources.Load`, вызовы из кода и UnityEvents.

Unity Editor, переимпорт, Play Mode, тесты и новая сборка в рамках этого аудита не запускались. Это сохраняет требование единственного изменения — данного файла. Бинарные ресурсы оцениваются по метаданным, ссылкам и существующему BuildReport; не утверждается, что каждый ассет визуально проверен в игре или каждый аудиофайл прослушан. FPS, GC Alloc/frame и текущий размер релизного билда без новой сборки/профилирования не измерены.

Найден и прочитан без запуска Unity `Library/LastBuild.buildreport` от **10 сентября 2026**: WebGL, success, 0 errors, 355 warnings. Это **Development Build**: `options=137` расшифрован по локальной Unity DLL как `Development (1) | ShowBuiltPlayer (8) | CleanBuildCache (128)`. Это не `ConnectWithProfiler` и не `AllowDebugging`. Отчёт не подтверждает успешную сборку текущей ревизии. Его общий размер — 192 198 635 байт (183,29 MiB); WASM — 109 181 527 байт (104,12 MiB), data — 81 767 562 байт (77,98 MiB). Размер файла сборки, фактическую передачу по сети и импортированные данные внутри packed assets нельзя складывать или считать взаимозаменяемыми.

`ProfilerCaptures/FarmSimulator_HyperCasual_2026-06-11_22-26-15.data` — старый профиль, не актуальный замер; сопутствующая миниатюра просмотрена только для контекста. `codex-unity-compile.log` относится к запуску другой версии Unity 6000.4.6f1 в июне и завершается кодом 1: это не доказательство текущей ошибки компиляции. В логах shader workers есть ошибки отключения IPC; они тоже не равнозначны compile failure релиза.

## 1. Карта проекта и основных систем

### Инвентаризация

В `Assets` учтено **3 135 файлов без `.meta`, около 460,05 MiB исходников**: 59 сцен, 622 префаба, 296 `.asset`, 761 FBX, 566 PNG, 45 WAV и 12 MP3. Также 133 материала, 17 `.shader`, 6 `.shadergraph`, 42 `.anim`, 16 animator controllers, 1 AudioMixer, 8 TTF и 1 SpriteAtlas. Анимационные клипы внутри FBX в число 42 не входят. Всего 443 C#-файла; в `Assets/FarmingIsland` — 230 файлов, 61 111 строк с комментариями и Editor-кодом. Остальные C# принадлежат Plugins (111), ithappy (65), TMP (34), TutorialInfo (2), UI FX (1).

При проверке верхнеуровневых сериализованных ID найдено 102 `itemId`, 13 `buildingId`, 63 `recipeId`: пустых или повторяющихся значений среди этих записей не обнаружено. Все `ItemSpec` из `DailyQuestCatalog` имеют соответствующий `itemId` в ассетах. Это проверка конкретных полей, не гарантия уникальности всех scene-instance IDs.

### Поток игры

- Единственная включённая сцена — `Assets/FarmingIsland/Scenes/Level01.unity`. `_MainMenu`, `Level02`, `Level03` присутствуют в `ProjectSettings/EditorBuildSettings.asset`, но выключены.
- Основной namespace — `CryingSnow.FarmingIsland`, код — `Assets/FarmingIsland/Scripts/`.
- `IslandManager` управляет сеткой островов, разблокировками, кошельком и общим `GameData`. `Awake` собирает острова, инициализирует `ItemDatabase`, загружает local/cloud progress и применяет видимость. `Start` обновляет острова и запускает музыку.
- `GamePushService` и SDK создаются до загрузки сцены. Сервис связывает рекламу, паузу, облачный JSON, каталог покупок и постоянное право `AUTO_SELL`.
- Сохранения: `GameData` → событие `IslandManager.OnSaveGame` для снимков подсистем → JSON `SaveSystem` → локальный файл с именем сцены и поле GamePush `progress`. Выбор local/cloud — по `LastSavedUtcTicks` клиентских часов.
- Инвентарь обычных предметов сосуществует с отдельным кошельком `Wood/Stone/Plank/Brick`; изменение этой границы затрагивает строительство, награды, производство, интерфейс и миграцию сохранений.
- Фермерство: `Farm`, `Soil`, `Farmer`, старый `Silo` и новый `FarmWorkerHouse`. Добыча: `ResourceNode` + `ToolProgression`. Строительство: `BuildSite`, `BuildingManager`, `BuildingData`, `BuildingCost`.
- Производство: `ProductionBuilding` и рецепты `ProductionRecipeData`; кухня — отдельная система `KitchenBuilding`, использующая часть общих данных сохранения.
- Прогресс: `ExperienceManager`, `PerkManager`, `QuestManager`, ежедневные задания, ежедневный вход и награды за время. Выдача наград проходит через `RewardService`; `RewardPresentationManager` выдаёт награду немедленно, затем ставит её показ в очередь.
- UI: `UIManager` и специализированные окна. Часть окон сериализована в префабах, часть загружается через `Resources`, некоторые системы имеют fallback-создание интерфейса из кода.

| Система | Основные файлы относительно `Assets/FarmingIsland/Scripts/` | Связи и важные инварианты |
|---|---|---|
| Управление игроком | `Core/PlayerController.cs`, `ThirdPersonMovementProvider.cs`, `ThirdPersonCameraYawController.cs` | `CharacterController`, SimpleInput, Cinemachine, инструменты, состояние плавания и взаимодействия |
| Острова/экономика | `Island/IslandManager.cs`, `Island.cs`, `Purchaser.cs` | Сетка координат, списки островов, границы/дороги, кошелёк; порядок обхода влияет на save и стоимость |
| Инвентарь/каталог | `Inventories/Inventory.cs`, `ItemDatabase.cs`, `ItemData.cs`; `Economy/CoreResourceCatalog.cs` | `Resources.LoadAll<ItemData>("Items")`; размеры стека; обычные слоты и четыре ресурса в wallet |
| Фермы/работники | `Farming/Farm.cs`, `Soil.cs`, `Farmer.cs`, `FarmWorkerHouse.cs`, `Silo.cs` | Работа через корутины, перенос в хранилище, найм/улучшения, entitlement AutoSell |
| Добыча/инструменты | `Tools/ResourceNode.cs`, `ToolProgression.cs`, `ToolUpgradeDatabase.cs` | Список активных узлов, input, радиус/скорость/ёмкость, сегменты визуала |
| Животные | `Animals/AnimalHabitat.cs`, `AnimalHabitatResident.cs`, `AnimalController.cs`, `DairyAnimal.cs`, `FiberAnimal.cs` | Новая система habitats сосуществует со старыми компонентами продуктов и анимаций |
| Рыбалка | `Fishing/FishingSpot.cs`, `FishingTimingGame.cs`, `FishController.cs` | Чистая timing-модель + MonoBehaviour orchestration + `UI/HUD/FishingMinigameUI.cs` |
| Постройки | `Buildings/BuildSite.cs`, `BuildingManager.cs`, `BuildingCost.cs`, `ConstructionSiteMarker.cs` | Стабильные SiteId, материалы, blueprint/build state, world-space маркеры |
| Переработка/кухня | `Production/ProductionBuilding.cs`, `ProductionRecipeData.cs`, `KitchenBuilding.cs` | Очередь партий и готовые партии; кухня — отдельные слоты с UTC timestamps |
| Торговля | `Island/Props/Stall.cs`, `Island/Misc/Merchant.cs`, `Orders/OrderBoard.cs` | Продажа инвентаря, генерация заказов из доступного контента, перки цены |
| Прогресс/награды | `Progression/ExperienceManager.cs`, `Perks/PerkManager.cs`, `Quests/QuestManager.cs`, `DailyQuests/*`, `DailyRewards/*`, `PlaytimeRewards/*`, `Rewards/RewardService.cs` | События действий → опыт/квесты; конфиги и сохранённые индексы; grant до визуального показа |
| Внешняя платформа | `Integrations/GamePush/GamePushService.cs`; `Assets/Plugins/GamePush/` | SDK readiness, JSON field `progress`, ads callbacks, IAP; JS находится также в `.jspre`, не только в HTML |
| Косметика | `Customization/CustomizationManager.cs`, `CustomizationDatabase.cs`, `PlayerCustomizationView.cs`, `CustomizationPreviewController.cs` | Сохранённые ID, база моделей ithappy, замена/привязка визуала и preview |
| Локализация/оформление | `Localization/*`, `UI/GameFeel/*`, `Discovery/*`, `UI/RewardPresentation/*` | Таблицы + defaults/fallbacks; TMP, DOTween, очередь показа наград и обнаружений |
| Авторинг | `Scripts/Editor/*`, `Assets/FarmingIsland/Editor/*` | Некоторые builders автоматически изменяют контент при загрузке Editor; это часть цепочки сборки |

### Конфигурация релизной сцены

URP выбирается из `Assets/FarmingIsland/Settings/UniversalRenderPipelineAsset.asset` через **оба** `ProjectSettings/GraphicsSettings.asset` и `QualitySettings.asset`. Наличие `Assets/Settings/Mobile_RPAsset.asset` не означает, что WebGL использует его. Quality-профиль один, `Default`, WebGL выбирает индекс 0. `Resources` включает игровые базы/окна и сторонние примеры; пакетные `Resources` тоже могут попасть в билд.

Нужно различать три уровня запуска: до сцены создаются сервисы с `RuntimeInitializeOnLoadMethod`; `IslandManager.Awake` загружает общие данные; `Start` подсистем привязывает их к конкретным объектам. Простая перестановка `Awake`/`Start` или перевод всех менеджеров в `DontDestroyOnLoad` может нарушить существующий порядок.

## 2. Critical / High / Medium / Low

**Critical** — риск потери прогресса/оплаченного содержимого; **High** — существенный блокер UX, работоспособности, производительности или воспроизводимости релиза; **Medium** — локальная ошибка, стоимость, техническая хрупкость; **Low** — чистота/поддержка без доказанного серьёзного влияния. Уровень серьёзности не заменяет уверенность: ниже отдельно отмечены кодовый факт, историческое измерение и сценарий, требующий воспроизведения.

### C-01 — Critical: ненадёжное сохранение текущего прогресса в WebGL

**Подтверждено по коду; масштаб фактической потери требует браузерного теста.**

`Assets/FarmingIsland/Scripts/Island/IslandManager.cs:156` сохраняет при `OnDisable`, `OnApplicationPause(true)`, `OnApplicationQuit`; также есть явное сохранение права AutoSell и вызовы `SaveGameNow` из магазина специальных товаров. Регулярного снимка игрового состояния нет. `GamePushService.cs:827` включает auto-sync SDK, но строка `progress` обновляется только через `SaveCloudJson` (`:570`). SDK отправляет ранее установленную строку и не знает о текущих C#-объектах.

Закрытие вкладки нельзя считать надёжным save checkpoint: Web не поддерживает `OnApplicationQuit`. [Unity 6.3: OnApplicationQuit](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/MonoBehaviour.OnApplicationQuit.html).

Дополнительно в `Assets/WebGLTemplates/GamePush/index.html:63` нет `config.autoSyncPersistentDataPath`; собственного `JS_FileSystem_Sync`/`FS.syncfs` в проекте не найдено. `SaveSystem.cs:67` ограничивается `File.WriteAllText`. В установленном Unity 6000.3.6f1 `WebGLSupport/BuildTools/prejs/IdbFs.js:92` монтирует IDBFS с `autoPersist: !!Module['autoSyncPersistentDataPath']`. Нужен явно проверенный контракт сохранения в IndexedDB; одного наличия файла в виртуальной FS недостаточно.

**Проверка перед релизом:** чистый профиль браузера → добыча/строительство/награда → дождаться 30–60 секунд → закрыть вкладку без внутриигрового перехода → открыть снова; повторить при недоступном SDK и после потери фокуса. Проверять содержимое cloud JSON и IndexedDB, а не только сообщения в консоли.

**Рекомендация:** согласованный dirty/snapshot/autosave, немедленные checkpoints важных транзакций, подтверждённая запись локально и обработка результата cloud sync. Не добавлять полную сериализацию в каждый `Update`.

### C-02 — Critical: consumable-покупка потребляется до надёжной выдачи и сохранения

**Подтверждён опасный порядок операций; потеря возникает при прерывании транзакции.**

`Assets/FarmingIsland/Scripts/Integrations/GamePush/GamePushService.cs:317` вызывает `GP_Payments.Purchase` → `Consume` → callback окна. Только затем `Assets/FarmingIsland/Scripts/UI/Merchant/SpecialGoodsShopWindow.cs:243` проверяет место, добавляет предмет и вызывает `SaveGameNow`. Если вкладка закрыта после успешного consume, но до устойчивого сохранения, платёж уже потреблён, а награда может отсутствовать. При невозможности добавить предмет код лишь пишет ошибку (`:264`); журнала недоставленных оплаченных наград нет.

Это актуальный путь: `Assets/FarmingIsland/Resources/Data/SpecialGoodsCatalog.asset` включает реальные покупки `SPECIAL_BEE_KIT`, `SPECIAL_FISHING_NET`, `SPECIAL_CRAB_CAGE`. Проверка свободного места до оплаты и запрет обычного закрытия окна во время покупки уже есть, но не покрывают закрытие браузера, потерю сети и перезагрузку сцены.

**Рекомендация:** долговечный журнал транзакций/недоставленных наград с идемпотентной выдачей и восстановлением. Простая перестановка consume и grant может создать дублирование, поэтому этот участок нельзя чинить без тестов interrupted purchase/retry/reload.

### H-01 — High: отсутствует сигнал GameReady

`Assets/Plugins/GamePush/Data/ProjectData.cs:8`: `GAMEREADY_AUTOCALL = false`. Единственный вызов `GP_Game.GameReady` находится под этой проверкой в `Runtime/Modules/GP_Init.cs:50`. В игровом коде и сериализованных UnityEvents вызовов `GameReady`, `GameplayStart`, `GameplayStop` не найдено. JS-autocall в `Assets/Plugins/GamePush/JS/_gpInit.jspre` закомментирован. Возможен неверный статус загрузки/игровой сессии на площадке; конкретное поведение зависит от целевой площадки. Вызывать готовность после готовности игры к управлению, проверить на площадке.

### H-02 — High: сохранения зависят от порядка островов и не имеют полноценной миграции

`IslandManager.cs:123,617` получает острова обходом и применяет `List<bool>` только при полном совпадении количества. При перестановке островов прогресс может примениться к другим островам; при изменении количества — не примениться. `GameData.cs:46` повышает `SaveVersion` до 3, но само повышение номера не мигрирует positional IDs и содержимое данных. Не менять порядок/число островов и идентификаторы контента перед релизом без миграции и старых save fixtures.

### H-03 — High: накопленная мука может стать несобираемой

**Подтверждено действующим рецептом и ограничениями инвентаря.** `Production/ProductionBuilding.cs:60` считает загруженными только queued+active партии, исключая готовые. Новые партии можно добавлять после завершения старых. `CanCollect/TryCollect` (`:170`) требуют место для **всех** `CompletedBatches`, частичного сбора нет. На `Level01.unity:119655` работает `windmill_01_production`, рецепт `Assets/FarmingIsland/Resources/ProductionRecipes/WindmillFlour.asset:22`: 5 Wheat → 10 Flour; `Resources/Items/Flour.asset:24` ограничивает стек 64, wallet на неё не распространяется. Ёмкость 18–45 слотов определяется `Resources/Data/ToolUpgradeDatabase.asset:159` и `Inventories/Inventory.cs:336`.

При 18 слотах 116 готовых базовых партий дают 1 160 муки при ёмкости пустой сумки 1 152. Улучшение сумки временно помогает; при 45 слотах уже 289 партий (2 890 > 2 880) не помещаются даже в максимальный инвентарь. При удвоенном выходе достаточно 145 партий. Нужны частичная выдача либо ограничение готового склада; нельзя молча обнулять готовые партии.

### H-04 — High: 16 небольших UI-изображений дали около 96,18 MiB импортированных данных

**Измерено в BuildReport от 10 сентября, подтверждены текущие исходные размеры и импортёры.** Это PNG 1254×1254:

- `Assets/FarmingIsland/Sprites/Buildings/`: `WaterSource.png`, `ToolWorkshop.png`, `StoneCutter.png`, `Sawmill.png`, `CowBarn.png`, `WorkerHouse.png`, `CrabTrap.png`, `Apiary.png`, `Windmill.png`, `FishTrap.png`, `ChickenCoop.png`, `Kitchen.png`, `LlamaPen.png`.
- `Assets/FarmingIsland/Textures/ConstructionIcons/`: `CrabCage.png`, `FishingNet.png`, `BeeKit.png`.

Каждая занимает примерно 6,01 MiB в packed/imported отчёте, что близко к несжатой RGBA-картинке такого размера. У 13 Buildings корневое поле `maxTextureSize: 1024`, но `DefaultTexturePlatform.maxTextureSize: 2048`, WebGL override выключен; у трёх ConstructionIcons лимиты 2048. Поэтому одно корневое число в `.meta` нельзя принимать за фактический размер WebGL-текстуры. Нужны проверка эффективных platform settings и новый BuildReport. `isReadable` уже выключен: экономия не сводится к отключению Read/Write.

Первый кандидат — WebGL-лимит 256/512 для этих иконок с визуальной проверкой самого крупного карточного вида, подходящая compression и атлас там, где это улучшает batching. Сокращение raw импортированных данных не равно такому же сокращению Brotli/gzip.

### H-05 — High: WebGL использует дорогой графический профиль

`Assets/FarmingIsland/Settings/UniversalRenderPipelineAsset.asset`: HDR, MSAA 4×, depth/opaque textures, main-light shadow map 2048, distance 60 и три каскада. В `UniversalRenderPipelineAsset_Renderer.asset` включены SSAO (с downsample), forced depth priming и промежуточный render target. В HTML нет ограничения `devicePixelRatio`; на экранах с высоким DPR количество пикселей растёт дополнительно. Это подтверждённая комбинация настроек, но FPS-падение на конкретном устройстве пока не измерено.

**Учтён реальный runtime override:** `Core/GraphicsManager.cs:31` при старте задаёт target 60 FPS, render scale из prefs (**по умолчанию 0,75**, хотя asset хранит 1), а солнцу — Hard shadows либо None. `Prefabs/Core/GraphicsManager.prefab:47` ссылается на тот же активный URP и присутствует в Level01. Следовательно, нельзя считать asset renderScale=1 и soft-shadow capability фактическим состоянием каждого кадра. Существующий ползунок уже даёт диапазон scale 0,5–1.

Приоритет — отдельный проверяемый WebGL-профиль и A/B замеры HDR, SSAO, MSAA, depth/opaque, теней и DPR по одному. Depth/opaque нельзя отключать вслепую: вода, SSAO и другие эффекты могут зависеть от них.

### H-06 — High: автоматические Editor-builders меняют входные данные релиза

`Assets/FarmingIsland/Scripts/Editor/AnimalHabitatSceneConnector.cs:28` запускается через `InitializeOnLoad/delayCall` при активной Level01; `:163` меняет объекты, `:169` помечает сцену dirty и сохраняет. `GameplayUiPrefabBuilder.cs:68` автоматически rebuild-ит устаревшие UI по маркерам иерархии. `AnimalHabitatContentBuilder.cs:119` при отсутствующем ассете вызывает пересоздание/обновление набора definitions/habitats.

Это риск воспроизводимости: открытие свежего checkout может изменить сцену/настроенные значения ещё до Build. Editor-папка исключает код из player, но не его влияние на артефакты до сборки. Нужны явный authoring step, проверка идемпотентности и clean diff перед релизом. Не запускать массовый rebuild в последний момент.

### H-07 — High: косметика не перепривязывает progress после перезагрузки сцены

**Подтверждён lifecycle-дефект; запускающий сценарий — reload, в том числе после позднего cloud.** `Customization/CustomizationManager.cs:32` переживает смену сцены (`DontDestroyOnLoad`), `LoadProgress:309` после первого запуска возвращается по `progressLoaded`. Менеджер продолжает хранить прежний `CustomizationProgressData`, owned/equipped collections. Новый `IslandManager` загружает другой `GameData`, а новый CustomizationManager уничтожается как дубликат. Методы `SyncOwnedItemsToProgress:393`/`SyncEquippedItemsToProgress:402` меняют старый объект. После reload новые косметические покупки/награды могут не попасть в сохраняемый GameData или перекрыть показ новой облачной экипировки старым состоянием.

`FindPlayerView:386` умеет заново найти уничтоженный view — поэтому проблема не сводится к всегда отсутствующему визуалу. Основное нарушение — источник progress; preview controller тоже требует проверки повторной привязки. Нужен тест local→late-cloud reload→grant/equip→save→полный перезапуск и явный контракт привязки persistent-сервисов к новой игровой сессии.

### M-01 — Medium: локальное сохранение неатомарно и не защищено от ошибок I/O

`SaveSystem.cs:13,22,59,67`: прямые чтение/перезапись файла без backup, временного файла или обработки исключений I/O. Обработан только JSON parse. Сбой записи может оборвать весь `SaveGameData` до отправки в cloud; некорректный JSON возвращает null и может быть заменён новым прогрессом. Нужны recovery, понятный результат сохранения и сохранение повреждённого исходника для диагностики.

### M-02 — Medium: облачные конфликты решаются только клиентским временем

`IslandManager.cs:681,712` сравнивает `DateTime.UtcNow.Ticks`; более новый cloud вызывает перезагрузку текущей сцены, более новый local отправляется в cloud. Нет server revision, account binding, подтверждения конфликта или ожидания cloud до начала игры. Часы устройства и поздняя инициализация SDK могут привести к откату/перезаписи. `SaveCloudJson` возвращает true после отправки запроса, не после подтверждённого sync; на `GP_Player.OnSyncError` игровая логика не подписана.

### M-03 — Medium: семантика наград за время требует решения перед релизом

`PlaytimeRewardManager.cs:38,171,185,199` явно сбрасывает таймер и список полученных наград на каждом старте и сохраняет пустой `PlaytimeRewardProgressData`. Это реализованные **сессионные** награды, хотя структура содержит дату и сохранённые секунды. Повторный вход позволяет снова проходить milestones; прежнее время теряется. Это не автоматически ошибка: необходимо зафиксировать ожидаемый дизайн. `Update:56` считает `unscaledDeltaTime` и продолжает отсчёт во время игровой паузы/рекламы.

### M-04 — Medium: ежедневные награды и задания доверяют локальным часам

`DailyLoginManager.cs:193`, `DailyQuestManager.cs:439`, `PlaytimeRewardManager.cs:194` используют `DateTime.Now` и сравнение строк дат. Перевод часов вперёд/назад меняет доступность; отсутствует проверка монотонности/доверенного времени. У daily quests смена дня проверяется раз в 30 секунд, поэтому важно проверить claim на границе суток. Не менять часовой пояс сброса без понимания поведения существующих сохранений.

### M-05 — Medium: восстановление HUD включает выключенные dev/legacy-кнопки

`UI/Core/UIManager.cs:540` (`ToggleHUD`) безусловно делает `SetActive(active)` всем `huds`, не сохраняя исходную видимость. `Assets/FarmingIsland/Prefabs/UI/UIManager.prefab:8370` содержит inactive `TESTING_1M_COINS_REMOVE`, а `:8751` — его ссылку в `huds` вместе с Minimap/Settings. В instance `Level01.unity:233876` нет удаления этого GO или override данного поля. Закрытие окон, которые вызывают `ToggleHUD(true)`, возвращает кнопку.

В обычном release команда миллиона монет не работает из-за compile guards, поэтому это видимый dev-элемент без действия. В Development Build guard разрешает начисление: такую сборку нельзя публиковать как релиз. Восстановление скрытой миникарты дополнительно открывает legacy navigation; проверить попытку перехода в выключенные `Level02/Level03` со старым сохранением.

### M-06 — Medium: закрытое окно инвентаря делает лишнюю работу

`UIManager.cs:293` обновляет `InventoryWindow.Refresh` при обновлении инвентаря независимо от видимости. `UI/Inventory/InventoryWindow.cs:82` проходит слоты, заполняет значения и вызывает `LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect)`. Это происходит и для окна, скрытого через `SetActive(false)`. Во время массового сбора и выдачи наград нужна проверка числа повторных refresh за кадр. Безопасное направление — dirty flag, один refresh при открытии/в конце кадра и обновление изменённых слотов.

### M-07 — Medium: первый язык выбирается разными правилами

`Localization/LocalizationManager.cs:194` выбирает Russian для русской системы, иначе `defaultLanguage`. В `Level01.unity:35669` defaultLanguage=0 (Russian), `useSystemLanguageOnFirstLaunch=1`. Поэтому после Awake чистый запуск на английской системе также получает русский. Статический fallback до появления менеджера (`:212`) выбирает English для нерусской системы. Результат может зависеть от момента первого обращения. Согласовать продуктовую политику и проверить чистые prefs на RU/EN; не предполагать, что флаг useSystemLanguage уже обеспечивает оба языка.

### M-08 — Medium: save-подписки имеют неодинаковый жизненный цикл

`Inventories/Inventory.cs:167`, `Farming/Silo.cs:167` используют анонимные save handlers без отписки; `Quests/QuestManager.cs:84` также подписывается без соответствующей отписки. Это риск удержания/вызова старых объектов, если publisher живёт дольше subscriber, а не доказательство постоянной утечки при обычном полном закрытии сцены. `DailyQuests/DailyQuestManager.cs:59,78` имеет обратную проблему: подписка в Start, отписка в OnDisable, но повторный OnEnable возвращает только QuestEvents. После повторной активации компонент выпадает из save-события. `FarmWorkerHouse` уже использует именованные подписки — можно принять этот стиль без массовой переписи архитектуры.

### M-09 — Medium: миграция старой кухни может потерять накопленные партии

`Production/KitchenBuilding.cs:917` (`MigrateLegacyProgress`) переносит в `KitchenSlots[0]` одну готовую/активную запись, затем `:989` обнуляет прежние queued/completed/active поля. Если старое сохранение содержит несколько готовых или ожидающих партий, остаток не представлен новыми слотами. Это миграционный сценарий, не ошибка нового сохранения. Нужны fixtures старой версии с 0/1/несколькими партиями и явное правило компенсации/переноса.

### M-10 — Medium: существенный пакетный контент входит в WebGL без найденного gameplay usage

В историческом BuildReport `Packages/com.unity.ai.inference/` занимает **9,54 MiB** импортированных данных; один `Runtime/Core/Resources/Sentis/ComputeShaders/ConvGeneric.compute` — **6,51 MiB**. Поиск по `Assets` не обнаружил `Unity.Inference`, `Unity.Sentis`, `ModelAsset`, `WorkerFactory`, `IWorker`, `Unity.VisualScripting` в игровом коде/сериализованном контенте. Это сильный кандидат на исключение после проверки dependencies, а не вывод «любой Editor-пакет добавляет весь свой размер в player». См. план пакетов в разделе 6.

### M-11 — Medium: пауза SDK представлена одним флагом при нескольких причинах

`GamePushService.cs:129,857,873` подписан и на GP_Game pause/resume, и на старт/закрытие разных рекламных форматов. Любой close вызывает ResumeGame, который восстанавливает timeScale/audio по одному `pausedByService`; он не проверяет, остаётся ли другая причина паузы. `ProjectData.AUTO_PAUSE_ON_ADS=false`, поэтому собственный service реально отвечает за паузу. Сценарий для воспроизведения: реклама + уход из вкладки/оверлей площадки + возврат/закрытие в разном порядке. Не объявлять подтверждённым постоянное продолжение игры под рекламой: порядок событий зависит от SDK/площадки. Нужны reason-based pause и проверка `unscaled` UI/наград за время.

### M-12 — Medium: WebGL deployment и память пока не подтверждены релизным замером

`ProjectSettings/ProjectSettings.asset:829` хранит Gzip (`webGLCompressionFormat=1`), decompression fallback=0, data caching=1, diagnostics/debug symbols=0, filename hashes=0; initial memory=32 MiB, max=2048 MiB, geometric growth=20% с cap 96 MiB, threads=0. Маленький initial heap рядом с тяжёлой загрузкой — кандидат на рост памяти/паузы, но не доказательство OOM. Max=2 GiB не означает резервирование 2 GiB при запуске и не гарантирует доступность столько памяти на мобильном устройстве.

При fallback=0 hosting должен отдавать корректный `Content-Encoding: gzip`; для WASM также требуется правильный MIME. Нужны проверка реального ответа сервера и обновления кэша после публикации. Переключение на Brotli имеет смысл только вместе с поддержкой hosting. Значения compression enum сверены с [Unity reference source](https://raw.githubusercontent.com/Unity-Technologies/UnityCsReference/master/Editor/Mono/PlayerSettingsWebGL.bindings.cs).

### M-13 — Medium: нет автоматического release regression suite

`Tests/FishingTimingGameTests.cs` — самостоятельный `Main` с полезными проверками timing, FPS-независимости, окон и ввода; он находится **вне Assets**, без собственного test project/Unity test assembly. В `Assets/**/*.cs` не найдены `[Test]`, `[TestCase]`, `[UnityTest]` или NUnit-импорты. Установка `com.unity.test-framework` и наличие `nunit.framework` в старом билде не означают, что пользовательские тесты запускаются. Save/reload, cloud, purchases, migration и сборка UI автоматизированно не подтверждены. При последующих исправлениях первыми нужны тесты транзакций и миграции, а не тесты каждого декоративного компонента.

### Low и локальные замечания

| ID | Факт и точное место | Ограничение / действие |
|---|---|---|
| L-01 | `UI/OrderBoard/OrderBoardSlotUI.cs:164` задаёт название при SetOrder; `OnLanguageChanged:212` меняет только Sell/Remove | Название остаётся на прежнем языке до SetOrder/переоткрытия; воспроизвести смену языка у существующей карточки |
| L-02 | `UI/Interaction/PlayerInteraction.cs:443` использует отсутствующий ключ `ui.interaction.use` с русским fallback | Срабатывает при отсутствии подписи interaction; добавить локализацию после проверки этого состояния |
| L-03 | `Quests/QuestManager.cs:265` dynamic reward — экспонента без cap; pendingContentQuests не сохраняются | В обоих UIManager prefab `useDynamicProgression:0`; это риск будущего включения, не текущая экономика |
| L-04 | `Assets/Plugins/GamePush/Editor/BuildModifications.cs:11` автоматически архивирует output любого build target; после `_99.zip` молча не делает новый архив | Нужна проверка артефакта, target filter и явный результат; не влияет на кадр WebGL |
| L-05 | Несколько отсутствующих GUID в obsolete полях и TMP demos, перечислены в разделе 5 | Не путать с подтверждёнными missing gameplay scripts; сначала установить назначение поля |
| L-06 | `InventoryData`, `SiloData`, старые/новые progress-поля и fallback UI дублируют представление состояния | Не удалять по названию legacy; использовать как вход для поэтапного рефакторинга |

## 3. Топ мест для оптимизации

Порядок — по ожидаемой отдаче с учётом доказательств. Ниже **нет измеренных миллисекунд или Alloc/frame текущего билда**. В Web GC отличается от native: сборка мусора ограничена концом кадра, поэтому кратковременные большие выделения и длинные синхронные операции особенно важны. [Unity 6.3: Web memory](https://docs.unity3d.com/6000.3/Documentation/Manual/webgl-memory.html).

| Приоритет | Файл / метод | Реальная частота и проблема | Направление и проверка |
|---|---|---|---|
| 1 | 16 PNG из H-04 и их `.meta` | Около 96,18 MiB imported в старом билде; нагрузка загрузки/памяти | Эффективный WebGL max size, compression, измерение memory/build; визуальная проверка иконок 256/512 |
| 2 | Активный URP/renderer из H-05; `Core/GraphicsManager.cs` | SSAO + HDR/MSAA + depth/opaque + shadow passes, multiplied by DPR; scale уже 0,75 default | GPU A/B тесты на слабом устройстве; менять один параметр за раз, сохранить вид воды |
| 3 | `UI/Inventory/InventoryWindow.cs:82`, `UI/Core/UIManager.cs:293` | Refresh и force layout у закрытого окна, на события сбора/выдачи | Dirty flag/changed slots, coalescing за кадр; измерить Canvas.BuildBatch/Layout и GC во время harvest |
| 4 | `UI/Production/KitchenWindow.cs:183`, `ProductionWindow.cs:140`, `UI/Animal/AnimalHabitatWindow.cs:106` | Открытые окна полностью refresh-ятся каждые 0,2 с; строки/иконки/названия обновляются вместе с таймером | Статическая карточка при bind, динамический таймер отдельно; события количества/состояния |
| 5 | `KitchenWindow.Show:194` → `RebuildRecipeList:288`; `AnimalHabitatWindow.Show:117` → `RebuildCards:523` | Destroy/Instantiate всех карточек на каждом открытии | Переиспользование карточек по recipe/species ID; повторное открытие 20 раз, проверка listeners и памяти |
| 6 | `Farming/Farmer.cs:281` (`Work`), `:242` (`MoveTo`), `Inventories/Inventory.cs:22` (`SumItems`) | Корутины работают каждый кадр; сумма Items вычисляется повторно, включая stopCondition; инструменты SetActive/animator SetInteger пишутся без смены state | Кэш суммарного количества с одной точкой инвалидации, смена визуального state только по событию; профилировать 0/8 работников |
| 7 | `Tools/ResourceNode.cs:198,210,369` | При попытке добычи создаётся `List<ResourceNode>` и проход ActiveNodes; при заполненном инвентаре удержание ввода может повторять неуспешную попытку | Reusable buffer, throttle failed attempts, ранние проверки; spatial index лишь если размер active registry оправдывает |
| 8 | `Core/PlayerController.cs:194,255,304` | UpdateSwimmingState/RaycastNonAlloc дважды за кадр; два CharacterController.Move | Сначала измерить и объяснить pre/post-move семантику; не объединять механически, тестировать берег/прыжок/плавание |
| 9 | `Customization/PlayerCustomizationView.cs:23`, `CustomizationManager.cs:369` | ApplyItems очищает весь визуал, собирает renderer/bone remap заново при apply/equip/preview/open/close | Diff по equip-group, reuse renderer/bone bindings; проверить несовместимые группы и материализацию preview |
| 10 | `Orders/OrderBoard.cs:460,540,550` | Resources catalog кэширован, но open/replace делают поиск доступных Farm/Animal и пересчёты | Реестр доступного контента и invalidate по unlock/build; приоритет ниже UI и текстур, не каждый кадр |
| 11 | `Island/IslandManager.cs:653`, `Data/GameData.cs:EnsureDefaults`, `Rewards/RewardService.cs:CanGrant` | Full JSON + новая коллекция unlock state; EnsureDefaults сканирует вложенные списки, ToolProgress использует Enum.GetValues; grant выделяет dictionary и ищет игрока | Save scheduler/compact JSON после корректности; кэш player reference и разумное переиспользование буферов, не менять атомарность награды |
| 12 | `Animals/AnimalController.cs:95,130,150` | Перемещение через покадровые корутины, WaitForSeconds/новая coroutine на циклах поведения | Измерить поздний остров с большим числом животных; cadence/culling/animation state updates, не полный AI rewrite |
| 13 | `Shaders/Construction Glow.shader:18`, `Resources/VFX/ConstructionSiteMarker.prefab` | Additive transparent, ZWrite Off, Cull Off; несколько маркеров/частиц могут давать overdraw | Frame Debugger/overdraw на стройках; уменьшение площади/числа слоёв по замеру, visibility coordinator уже существует |
| 14 | `Sounds/BGM/1_John_Bartmann_-_Gypsy_Doo_Wop.wav`, `Core/AudioManager.cs` | Активная музыка source19,19 MiB/packed2,67 MiB, preload + DecompressOnLoad, stereo quality1 | Снизить качество/длину после прослушивания; Web audio память/старт измерить отдельно, не переносить native streaming советы автоматически |

**Уже сделано правильно — не создавать ложные задачи:**

- `PlayerRunDebris.cs:75` создаёт Mesh/ParticleSystem лениво один раз, `EmitParams` — struct; `OnDestroy:129` уничтожает mesh. `MeshDebrisFactory` не вызывается на каждый шаг и не используется ResourceNode.
- `PoolManager.cs:39` — dormant legacy component, но задаёт DOTween capacity. Это не действующий пул всех дропов и не доказательство постоянного Instantiate/Destroy предметов.
- `Animal.cs:11,82` кэширует WaitForSeconds и обновляет производство примерно 4 раза в секунду; нельзя считать каждое животное полным production Update на 60 Hz.
- `ResourceNode.LateUpdate:712` имеет ранний выход; spring работает после удара. Нет доказанного полного сканирования ActiveNodes всеми узлами каждый кадр без взаимодействия.
- `PerkManager.GetEffectValue:173` читает кэш dictionary; не пересчитывает все перки при каждом движении игрока.
- `ConstructionMarkerVisibility.cs:10,60` уже использует общий проход раз в 0,25 с. `OrderBoard` имеет `catalogBuilt` guard.
- `AudioManager.Awake` строит LINQ lookup один раз; поиск клипа затем dictionary. Два AudioSource создаются один раз, не на каждый звук; есть cooldown 0,05 с.
- `Physics.RaycastNonAlloc`, `m_AutoSyncTransforms:0`, `m_ReuseCollisionCallbacks:1`, SRP Batcher и dynamic batching уже присутствуют. Их существование не доказывает идеальную производительность, но важно для выбора следующего шага.

### Физика, материалы, меши и анимации

`ProjectSettings/TimeManager.asset`: fixed timestep 0,02 с, maximum allowed timestep ≈0,333 с; при просадке возможна серия догоняющих physics steps. `DynamicsManager.asset` использует обычный broadphase, collision matrix и hit triggers. Не уменьшать physics rate и не выключать слои без проверки CharacterController, триггеров островов/станков/рыбалки и переносов предметов.

WebGL static batching выключен, dynamic включён (`ProjectSettings.asset:509`), SRP Batcher включён в активном URP. Отмечать весь мир static опасно: острова активируются, меняют сетку/масштаб, стройки и ресурсы анимируются. Сначала Frame Debugger: draw calls, SetPass, причины batch break, число material instances. Отсутствие статического batching само по себе не является багом.

Только 2 из 761 FBX явно имеют Read/Write=1: `Models/Animals/Camel.fbx` и `Models/Islands/Bridge.fbx`. Массовая рекомендация выключить Read/Write всем моделям не даст ожидаемого выигрыша. Эти два — кандидаты только после проверки runtime mesh API/коллайдеров. Animator controllers, rig/bone hierarchy и clip names связаны с рабочими, животными и косметикой; смена rig или aggressive animation compression требует визуального прогона.

Custom shaders: `Palette Studs Lit.shader`, `Palette Tree Studs Lit.shader` содержат варианты main/additional light/shadow/fog; `Simple Water.shadergraph` имеет Depth Fade; `Construction Glow.shader` — прозрачный additive unlit. `Scalable Grid Prototype Materials/ShaderGraphs/ScaleTilingShader.shadergraph` — дополнительный prototype-кандидат по dependencies. Stripping/смену шейдера делать только после сверки материалов и runtime keywords. `GraphicsSettings.asset` сохраняет набор Always Included и lightmap/fog вариантов; сокращение требует build comparison, а не удаления всех «неочевидных» шейдеров.

## 4. Топ мест для рефакторинга

| Приоритет | Место | Почему стоит разделить / что сохранить |
|---|---|---|
| 1 | `IslandManager`, `SaveSystem`, `GameData`, `GamePushService` | Persistence смешана с сеткой, экономикой и lifecycle. Нужны snapshot, migrations, local durability, cloud conflict и transaction handling как отдельные контракты. Перед релизом исправлять только подтверждённые риски, сохраняя формат совместимым |
| 2 | `CustomizationManager` и другие persistent managers | Явная игровая сессия и перепривязка после SceneManager reload; убрать stale progress refs. Не переводить произвольно всё в singleton или всё обратно в scene scope |
| 3 | Большие UI-окна | KitchenWindow 2329 строк, WorkerHouseWindow 1853, RewardHubWindow 1474, MerchantWindow 1413, AnimalHabitatWindow 1395, ProductionWindow 1247, WorkbenchWindow 1214. В одном классе binding, создание layout, локализация, таймер, валюты, input и upgrade cards. Разделить view binding, presenter, reusable cards и editor authoring |
| 4 | `PlayerController` (1055 строк), `ResourceNode` | Оркестрация движения/плавания/инструментов/взаимодействия и добычи/визуала/регенерации. Отделять state/selection/feedback постепенно; не менять точные тайминги harvest и physics в рамках «чистки» |
| 5 | `ProductionBuilding`, `KitchenBuilding`, `ProductionRecipeData`, `BuildingCost`, `ToolProgression` | Повторяются HasEnough→Spend→Grant и UI formatting. Нужен агрегированный atomic transfer для набора ресурсов; общая capacity-проверка. При этом production Time.deltaTime и kitchen UTC finish time имеют **разную** семантику offline/pause |
| 6 | `Farming/FarmWorkerHouse`, `Silo`, `InventoryData`, `FarmWorkerHouseProgressData` | CarriedAmount и worker InventoryData — два источника переносимого количества. Восстановление CarriedAmount (`FarmWorkerHouse:722`) может затем быть заменено Inventory.Start; штатные значения могут совпадать, но миграции хрупки. Сохранить совместимость silo storage/UI |
| 7 | `UIManager` + Open/Close у OrderBoard/Customization/Production/WorkerHouse | Каждый отдельно управляет IsControllable, HUD, joystick и callback закрытия. Нужен единый владелец modal state/pause reasons; исключить возврат управления при ещё открытом другом окне/SDK overlay |
| 8 | `Scripts/Editor/*Builder*`, scene connectors, runtime fallback layout | Несколько источников истины: генератор, asset, runtime migration. Долгосрочно — explicit build-content command + version stamp + read-only validator; не восстанавливать всё по одному отсутствующему маркеру |
| 9 | `LocalizationManager`, `LocalizationDefaults`, `LocalizedString`, `ItemData` | Повторные нормализации/format-name для ключей, дублирующиеся правила выбора языка и fallback. Стабильные явные keys + кэш до смены языка; сохранять динамически локализуемые значения |
| 10 | Events/registries | Унифицировать симметрию subscribe/unsubscribe; заменить оправданные частые FindObject на registry/context. Не заменять все разовые startup Find на сложную DI-систему ради самого паттерна |

Дублирование данных не всегда ошибка: `DailyQuestCatalog` сознательно генерирует повторяющиеся resource quests, а `DailyQuestConfig` содержит баланс генерации (activeQuestCount=4, цикл completion=3, награда 10 diamonds). Save DTO с устаревшими полями часто нужны для миграции. Перед объединением `BuildingProgressData`, `Sites/BuiltSiteIds` и production/kitchen полей нужно определить, кто их читает при загрузке старой версии.

**Латентная проблема транзакций:** `ProductionRecipeData.CanAddOutputs:85` проверяет каждый output отдельно, `AddOutputs:113` игнорирует результат AddItem. Два разных output могут по отдельности помещаться в последний слот, но не вместе; аналогично повторные строки одного input/cost могут проходить раздельную проверку. Все 63 текущих recipe assets имеют **один output**, поэтому это не доказанная потеря текущего multi-output рецепта. Устранять до добавления таких рецептов; не путать с действующим H-03.

## 5. Тестовый, legacy и потенциально неиспользуемый контент

### Как оценивалась достижимость

Построен консервативный граф GUID по текстовым Assets и `.meta` со сверкой GUID установленных PackageCache. Корни для проектных ассетов: Level01, **267 файлов runtime Resources**, player/graphics/settings refs; preloaded assets пусты. В этом графе достигнуто **1 721 файл Assets**, включая 392 prefab, 341 FBX, 457 PNG, 48 материалов, 230 `.asset`, 37 WAV, 12 MP3. Вне графа — 230 prefab, 420 FBX, 109 PNG, 85 материалов, 66 `.asset`, 58 сцен. Эти категории не перечисляют все типы файлов, поэтому их не следует складывать как полный размер проекта.

Это список **кандидатов для последующей проверки**, не список удаления: граф не является `AssetDatabase.GetDependencies`/финальным build manifest, не разворачивает все binary subasset/fileID ссылки и все строковые загрузки, может учитывать inactive/obsolete поля. Пакетные Resources отдельно проверены по историческому BuildReport и не сводятся к числу 267 проектных файлов. C#-достижимость по GUID не используется как доказательство ненужности класса. В основном игровом графе не обнаружен подтверждённый отсутствующий gameplay MonoBehaviour script; есть отдельные stale/missing asset fields ниже.

### Кандидаты и контент, который нельзя ошибочно удалить

| Контент | Доказательство / текущий usage | Решение для подготовки |
|---|---|---|
| `Assets/_Recovery/0.unity`, `0 (1).unity`, `0 (2).unity`, `0 (3).unity`, `0 (4).unity` | Recovery-копии не включены в Build Settings; часть содержит старые test panels | Архив/удаление только после сравнения с Level01; вне Resources сами по себе не увеличивают текущий player |
| `Scenes/_MainMenu.unity`, `Level02.unity`, `Level03.unity` | Выключены в Build Settings, но legacy navigation/classes существуют | Кандидаты на исключение из релизного workflow, не на слепое удаление; сначала убрать недоступные переходы |
| `Prefabs/UI/UIManager 1.prefab` | Прямых GUID-ссылок среди project scenes/prefabs/assets/materials не найдено | Сильный кандидат старого UI; проверить editor tools/строковые пути перед удалением |
| `Scripts/UI/Core/MainMenu.cs` | Serialized usage только `_MainMenu.unity` | Не нужен старту текущего Level01, но нужен сохранённой menu-сцене |
| `TESTING_1M_COINS_REMOVE` внутри текущего UIManager | Скрыт первоначально, но включается общим ToggleHUD; действие разрешено в Development | Конкретная release-cleanup задача M-05, не hypothetical unused |
| `Scripts/UI/RewardPresentation/RewardPresentationTester.cs` | На `RewardTestPanel` текущего `UIManager.prefab:11818`; 5 кнопок с persistent Test* bindings, public grant без compile guard | Сам GO **inactive**, не входит в huds; в Level01 override активации не найден. Не утверждать доступный чит, но убрать из release UI или защитить до публикации |
| `Scripts/UI/HUD/FPSCounter.cs` | GUID есть в текущем UIManager; пишет TMP каждый Update | GO `FPSCounter` **inactive**, не входит в huds, в Level01 activation override не найден. Не учитывать его как текущие постоянные alloc/frame |
| `Scripts/UI/HUD/LineTension.cs` | Ссылки в обоих UIManager; FishingSpot скрывает legacy tension widget | Совместимость старой рыбалки, а не гарантированно безопасное удаление |
| `Scripts/Debug/KayKitAnimationPreview.cs`, `CuteCharacterAnimationPreview.cs` и animation test scene builders | Явный preview/test workflow | Кандидаты dev-сборки/authoring; проверить ссылки тестовых сцен, не перепривязывать production animations |
| `Scripts/Debug/EconomyTelemetryRecorder.cs` и `EconomyLogs/` | Телеметрия playtests; логи вне Assets, исключены `.gitignore` | Не считать CSV/JSON включёнными в WebGL и не использовать dev economy session как обычный fresh-game баланс |
| `Scripts/Data/LocalPlaytestSaveMode.cs` | IgnoreCloudSaves действует только `UNITY_EDITOR`; marker в persistentDataPath | Оставить для безопасных playtests; это не включённое в релиз отключение cloud |
| `Scripts/Core/PoolManager.cs` | Реальный компонент Level01, хотя пул legacy dormant; задаёт DOTween capacity | Не удалять только по слову legacy; отдельный маленький рефактор позднее |
| `Scripts/Farming/Silo.cs`, `Prefabs/Buildings/Silo.prefab` | Реальные ссылки Level01; legacy worker flag по умолчанию false, но silo inventory/storage/upgrade/UI остаются | Не удалять вместе со «старыми работниками» |
| Legacy templates `OrderBoard` | Используются `RollAmount→GetLegacyBaseAmount` | Данные влияют на баланс актуальных заказов; не мусор |
| 102 ItemData, 63 recipe assets, customization database | Resources/string-ID загрузка; ItemDatabase грузит Items, кухня — каталог рецептов | Нельзя удалять «без ссылки из сцены»; они являются данными игровых каталогов |
| `Assets/TextMesh Pro/Examples & Extras/` | Demo scenes обычно вне билда, но **Resources** принудительно включаются; есть подтверждение 2,57 MiB в старом билде | Приоритетная выборочная очистка demo Resources с проверкой TMP fallback/материалов; TMP core Resources сохранить |
| `Assets/Plugins/SimpleInput/Example/`, `Assets/Plugins/GamePush/InitScene/AwaitInit.unity`, `Init.cs` | Не входят в build scene list; Init ожидает SDK и грузит index1 | Demo/init candidates; SDK не удалять — его Bootstrap не требует InitScene |
| `Assets/ithappy/Cute_Characters/Scenes/{Built-In_Scenes,HDRP_Scenes,URP_Scenes}/Demonstration.unity` | Демосцены не релизные; ThirdPersonCamera ссылается только из этих трёх сцен | Кандидаты; Models/Meshes/MyPrefabs отдельно сверять с CustomizationDatabase |
| ithappy `CharacterMover`, `MovePlayerInput`, `PlayerCamera`, `FacePicker/FaceMesh/FaceType` | Прямых scene/prefab/asset GUID-ссылок не найдено; editor CharacterCustomizationWindow создаёт MovePlayerInput через AddComponent | Runtime demo-кандидаты, но editor dependencies живы; не удалять классы по одному без компиляции authoring |
| `Assets/TEXTURES/UI_FX/UIFxSpinPulse.cs` | Используется ResourceDiscoveryToast и CustomizationItemSlot | Это живой LateUpdate visual component, не неиспользуемый файл из TEXTURES |
| `Assets/SimpleSky/Scenes/Demo.unity`, `Assets/TutorialInfo/` | Demo/readme content | Низкий приоритет; вне Resources отсутствие в player важнее удаления из checkout |
| `ArtSource/`, `BlenderSource/`, `tmp/`, `.vs/`, generated `.csproj`, `ProfilerCaptures/` | Находятся вне Assets | Не являются обычными входными ассетами player; чистка рабочего места не равна оптимизации скачивания |

### Дублирование файлов и данных

Побайтово одинаковые файлы (SHA-256) обнаружены в следующих группах; `.meta`/GUID и import settings могут различаться:

| Файлы | Размер одной копии / замечание |
|---|---|
| `Assets/TEXTURES/Perks/hummerPerk.png` и `Assets/FarmingIsland/Sprites/UI/ConstructionTools.png` | 625 070 bytes; возможна общая текстура, но проверить спрайты/import settings |
| `Assets/FarmingIsland/Models/Islands/Island.fbx` и `IslandWithStud.fbx` в той же папке | 259 532 bytes; разные prefab/material связи могут быть намеренными |
| `Assets/FarmingIsland/Models/MyBuildings/sign.fbx` и `Assets/FarmingIsland/Models/Trees/sign.fbx` | 19 644 bytes |
| `Assets/FarmingIsland/Resources/FishingRounded.png` и `Assets/FarmingIsland/Sprites/UI/Square_Rounded.png` | 932 bytes; выигрыш размера ничтожен, строковая Resources-загрузка повышает риск |
| `Assets/WebGLTemplates/GamePush/logo.png` и `Assets/Plugins/GamePush/Logo/logo.png` | 5 627 bytes; разные назначения — web template и SDK/editor |
| 13 `hexagons_medieval.png` в `Assets/fbx(unity)/tiles/{base,coast,rivers,roads,coast/waterless,rivers/waterless}`, `decoration/{nature,props}`, `buildings/{blue,green,neutral,red,yellow}` | По 15 783 bytes; унификация полезна лишь при реальном использовании нескольких копий |

Большие повторяющиеся куски layout/formatting в UI важнее экономии килобайтов одинаковых PNG. И наоборот, одинаковые bytes меша ещё не означают одинаковый материал, avatar, scale или animation import.

### Отсутствующие ссылки: классификация после проверки usage

| Путь / поле | Найденное состояние | Уровень уверенности |
|---|---|---|
| `Assets/FarmingIsland/Materials/Environments/Skybox.mat:65`, `_Tex` | GUID `7bc4a66a9be05cf42abaa4d65689df72` отсутствует; material используется Level01 | Shader fileID106 / `_SUNDISK_HIGH_QUALITY` указывают на procedural setup: вероятно старое cubemap-поле; не доказан broken skybox |
| `Assets/FarmingIsland/Prefabs/Effects/WaterSplash.prefab:4895`, `m_Mesh` | GUID `0c88a3dbff1a272428f73e8089ea8b53` отсутствует; effect используется `Prefabs/Islands/Purchaser.prefab:80` | Renderer mode0=billboard; missing mesh может не участвовать. Нужна визуальная проверка purchase effect |
| `Assets/FarmingIsland/Settings/UniversalRenderPipelineAsset_Renderer.asset:33`, `xrSystemData` | GUID `60e1133243b97e347b653163a8c01b64` отсутствует | Без XR не установлен WebGL gameplay blocker; сверить сериализацию URP версии17.3 |
| `Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Bangers SDF Logo.mat` и `Bangers SDF Logo - URP.mat` | Отсутствующие texture GUID `8b8c8a10edf94ddc8cc4cc4fcd5696a9`, `f8caea216d5e7af42872b30cd96a235f` | Demo Resources входят в player; кандидаты очистки |
| Там же `Roboto-Bold SDF - HDRP Unlit.mat`, `Unity SDF - HDRP LIT - Outline.mat`, `Unity SDF - HDRP LIT - Bloom.mat` | `m_Script` GUID `da692e001514ec24dbc4cca1949ff7e8` отсутствует | HDRP sample metadata, не потерянный игровой MonoBehaviour |

AudioMixer internal GUID и TMP generation GUID не классифицировались автоматически как broken external assets. Для надёжной проверки subasset fileID и missing animation bindings всё ещё нужен read-only validator внутри Unity на следующем этапе в отдельной рабочей копии: само открытие текущего проекта способно запустить изменяющие контент Editor-builders.

### TODO/FIXME, заглушки и dev-функции

В C# внутри `Assets/FarmingIsland` явных маркеров TODO/FIXME/HACK/XXX и `NotImplementedException` не найдено. Совпадение поиска HACK с именами `ShackleLeft/Right/Top` в KitchenWindow не является техническим долгом. Отсутствие таких комментариев не означает отсутствие незавершённых или временных решений.

Главные находки — не текстовые TODO, а работающие fallback/legacy ветви: `ResourceNode` Temporary Visual, старый tension UI, runtime layout regeneration, тестер реальной выдачи наград, InitScene с hard-coded scene1, Editor rebuild tools. `GamePushService` ContextMenu тесты/очистка cloud закрыты `UNITY_EDITOR`. `PoolManager` намеренно dormant. `DailyQuestDefinition.Rewards` и старые SO-поля не следует чистить, пока не сверены custom catalog и миграции. Само наличие `return null/false` при недоступности SDK/объекта не является заглушкой — часто это корректная обработка отсутствующей функции.

## 6. Возможности уменьшения размера WebGL-билда

### Подтверждённая исходная база

| Метрика старого Development Build | Значение | Как использовать |
|---|---:|---|
| Общий размер артефактов по summary | 183,29 MiB | Только историческое значение, не release network baseline |
| WASM | 104,12 MiB | Сначала новый **Release**, затем stripping/пакеты/LTO settings comparison |
| Data | 77,98 MiB | Не равно сумме serialized importedSize |
| Packed/imported assets суммарно | ≈183,94 MiB | Анализ вкладов типов/ассетов; не складывать с предыдущими строками |
| Texture2D | ≈134,65 MiB | Главный тип-кандидат; 96,18 MiB — 16 PNG из H-04 |
| Mesh | ≈21,57 MiB | Модели/детали/косметика, проверить usage и clip/mesh import |
| ComputeShader | ≈8,68 MiB | Существенная часть связана с AI Inference/Sentis |
| Audio | ≈5,45 MiB | Активная музыка ≈2,67 MiB packed |

**Приоритет 1 — иконки.** Проверить effective WebGL import у перечисленных 16 PNG, задавать platform override явно и сравнивать 256/512. Сами исходные PNG можно сохранить большого размера; выигрыш определяется импортом в player. Проверить alpha, читаемость мелких элементов, плотность пикселей карточки и atlas padding.

**Приоритет 2 — ненужные runtime Resources из пакетов и примеров.** `Resources` включаются независимо от прямой ссылки сцены; это подтверждается и официальным описанием Unity, и данным BuildReport. [Unity 6.3: Resources](https://docs.unity3d.com/6000.3/Documentation/Manual/LoadingResourcesatRuntime.html). Кандидаты: AI Inference 9,54 MiB и TMP Examples Resources 2,57 MiB imported. Сначала проверить все обращения и package dependency graph, затем отдельный build comparison. Не перемещать игровые `Items`, `ProductionRecipes`, UI-prefabs и TMP core Resources без замены строковых загрузок.

**Приоритет 3 — новая release-конфигурация кода.** `stripEngineCode=1` уже включён, managed stripping WebGL сохранён как1; compile/code-generation overrides не заданы. Текущий giant WASM нельзя «лечить» обещанием конкретного процента без новой сборки. Увеличивать stripping осторожно: GamePush использует JS→SendMessage callbacks и динамическое создание модулей; UI/runtime components тоже создаются из кода. Физически присутствующие runtime DLL в старом отчёте — ещё не доказательство исполнения каждой функции.

**Приоритет 4 — активное аудио.** `Assets/FarmingIsland/Sounds/BGM/1_John_Bartmann_-_Gypsy_Doo_Wop.wav` — 19,194 MiB исходник / 2,671 MiB packed. Текущий importer: DecompressOnLoad, preload, background load off, quality1, stereo. Сравнить качество кодирования/частоту/длину, проверить старт и runtime memory на Web. SFX оценивать по слышимой функции; короткие удары и UI clicks не переводить массово в streaming.

Три больших BGM вне текущего графа:

- `0_John_Bartmann_-_A_Kwela_Fella.wav` — 26,317 MiB, `_MainMenu`;
- `2_John_Bartmann_-_Nova_Serenade.wav` — 23,782 MiB, `Level02`;
- `3_John_Bartmann_-_Somewhere_Nice.wav` — 26,090 MiB, `Level03`.

Они дают **76,19 MiB размера исходного проекта**, но не найдены в историческом билде. Их удаление не обещает уменьшить релизный WebGL.

**Приоритет 5 — модели, косметика и shader variants.** Косметические базы удерживают модели/материалы косвенно; 420 FBX вне консервативного графа нельзя считать 420 удаляемыми игровыми моделями. Проверять импортированные меши и анимации по BuildReport, затем отключать ненужные clips/cameras/lights только в подтверждённых моделях. Все материалы shader variant stripping сопоставить с включёнными URP features, водой и runtime материалами. Безопаснее ограничить проверенный профиль, чем удалять shader assets по отсутствию прямой ссылки.

**Приоритет 6 — доставка.** Сравнить Gzip/Brotli на целевом hosting, correct headers и cache policy. `webGLDataCaching=1` ускоряет повторный визит, но не уменьшает первый download. `webGLNameFilesAsHashes=0` требует особенно аккуратного cache invalidation; это не доказательство текущего старого кэша. Не переносить игру на Addressables/remote AssetBundles непосредственно перед релизом: это меняет загрузку, lifecycle и отказоустойчивость.

### Пакеты: сохранить или проверить исключение

Все версии ниже взяты из `Packages/manifest.json`; транзитивные зависимости — из `packages-lock.json`.

| Пакет / группа | Usage и оценка | Рекомендация |
|---|---|---|
| URP17.3.0, Cinemachine2.10.5, UGUI2.0.0 | Действующий rendering/camera/UI | Сохранить; не обновлять major перед релизом |
| DOTween, SimpleInput, GamePush SDK1.8.1 в Assets | Реальная анимация/input/platform integration | Сохранить runtime части; примеры проверить отдельно |
| AI Inference2.6.1 | Gameplay usage не найден; **реальные** Resources в old build9,54 MiB | Приоритетный кандидат исключения с проверкой package/editor dependencies |
| AI Assistant2.9.0-pre.1 | Dev-инструмент и prerelease dependency, не найдено назначения в геймплее | Проверить отдельный минимальный release checkout; не считать автоматически причиной runtime размера |
| Visual Scripting1.9.9 | Gameplay usage не найден; Antlr runtime в историческом report | Кандидат после проверки графов/serialized types/stripping |
| Test Framework1.6.0 | Автоматический test suite проекта не подключён; nunit был в old runtime plugins | Не удалять из-за одного размера manifest; проверить влияние сборки и будущую test pipeline |
| MCP10.0.0 (Git) | Инструмент разработки, lock фиксирует commit; сам зависит от test-framework и modules | Не менять активный dev workflow вслепую; проверить exclusion в отдельной release-конфигурации |
| ProBuilder6.0.9 | **Реальные** using в SegmentedRockContentBuilder/SegmentedTreeContentBuilder | Не «неиспользуемый пакет»: нужен авторингу, generated mesh после этого проверять отдельно |
| AI Navigation2.0.9, Postprocessing3.5.1, Timeline1.8.10 | В проверенном gameplay C# нет NavMeshAgent/Surface, PostProcess/PlayableDirector usage; URP использует собственные volumes | Кандидаты после GUID/serialized component проверки; обычное `m_NavMeshLayer` у каждого GO — не использование AI Navigation |
| Input System1.18.0 | Gameplay пользуется SimpleInput; activeInputHandler=2 (Both), прямой InputAction/PlayerInput usage не найден | Проверить EventSystem, input modules, package dependencies; не отключать без mouse/touch/keyboard/iframe smoke |
| Collab Proxy, IDE Rider/VisualStudio, Multiplayer Center | Dev/editor-инструменты, multiplayer gameplay не обнаружен | Низкий приоритет размера player; удаление может уменьшить restore/import, выигрыш WASM не обещается |
| `com.unity.modules.*` | Многие подключены шаблоном; physics/audio/animation/particles/UI/webrequest реально используются | Сокращать только по доказанным зависимостям, с отдельной сборкой |

В `Assets` обнаружены только две DLL: runtime `Plugins/Demigiant/DOTween/DOTween.dll` и Editor DLL рядом; нативных `.a/.so/.bundle` в Assets нет. GamePush WebGL `.jslib`/`.jspre` реально нужны: сопоставлены **279 extern функций и 279 JS exports**, пропущенных bridge methods не найдено. Это проверка имён, не доказательство всех marshaling/callback сценариев. Имена старых generated `.csproj` для NiceVibrations/MoreMountains сами по себе не доказывают присутствие этих runtime плагинов в текущем Assets.

## 7. Возможные баги и release-risk места

Матрица воспроизведения для следующего этапа. Ни один из этих браузерных/Play Mode тестов в рамках текущей read-only работы не выдаётся за пройденный.

| Сценарий | Что должно быть доказано | Связанный риск |
|---|---|---|
| Чистый browser profile → поиграть → закрыть вкладку → снова открыть | Кошелёк, разблокировки, инструменты, инвентарь, квесты, работы/производство устойчиво сохранены | C-01 |
| То же при недоступном SDK, приватном режиме/ограниченной storage | Локальная деградация понятна, нет молчаливого подтверждения несуществующего save | C-01, M-01/02 |
| Старый local, новый cloud с задержкой сети | Правильный выбор прогресса; reload не даёт второй инициализации, stale косметики и потери свежих наград | H-07, M-02 |
| Clock skew между устройствами, два устройства, новая авторизация | Конфликт не решается случайной датой/чужим cached entitlement | M-02; account binding требует отдельной проверки, доступа к dashboard в аудите не было |
| Purchase → закрытие во время checkout/consume/grant/save; повторный вход и retry | Оплаченный предмет доставляется ровно один раз, pending payment восстанавливается | C-02 |
| Full inventory до/после оплаты, reload сцены во время callback | Нет consume без durable pending grant; нет повторной оплаты для получения старой покупки | C-02 |
| AutoSell: fresh user, owned user, offline после покупки, catalog fetch failure | Доступ соответствует подтверждённой покупке; временная сеть не отзывает право | GamePushService/MonetizationProgressData |
| Ads: success/no-fill/cancel, focus loss, nested overlay | Reward ровно один раз, timeScale/audio/joystick/управление корректно восстановлены | M-11 |
| 60 минут игры, reload на 4:59/5:01, смена суток | Семантика session/daily playtime согласована; нет неожиданного обнуления/повторной выдачи | M-03/04 |
| Windmill full ready storage выше 18×64 и 45×64 | Готовые товары можно забрать/разгрузить; очередь не создаёт постоянную блокировку | H-03 |
| Старый kitchen save с несколькими queued/completed | Полный перенос или явная компенсация, не потеря остальных партий | M-09 |
| Сбор фермером → сохранение в середине переноса → reload | Worker inventory, CarriedAmount и storage согласованы, нет duplication/loss | Двойное представление worker state |
| Закрытие каждого окна, конец рыбалки, nested open/close | Dev HUD не появляется; управление не возвращается преждевременно | M-05 и modal ownership |
| Minimap с legacy Level02/03 save | Нельзя выбрать сцену, отсутствующую в текущем build scene list | Legacy navigation |
| Первый запуск RU/EN + смена языка во всех открытых окнах | Стабильный язык, названия товаров/таймеры/кнопки/длинные строки обновляются | M-07, L-01/02 |
| После reload: equip, cosmetic reward, закрыть/открыть, полный restart | Состояние косметики связано с новым GameData и сохраняется | H-07 |
| Поздняя игра: все острова, 8 работников, животные, эффекты | P95/P99 frame time, GC spikes, heap peak и input latency укладываются в выбранный бюджет | Раздел 3 |
| UI: 20 повторных открытий kitchen/habitat/customization | Количество объектов/handlers/memory не растёт без ограничений | Instantiate/Destroy и event lifecycle |
| Web hosting: cold load, warm cache, обновлённая версия, gzip headers | SDK, WASM и data одной версии; корректные loading/retry/error states | M-12 |
| Fresh checkout → открыть Unity → import → build | Diff известных входных файлов контролируем; builders не меняют баланс неожиданно | H-06 |

Дополнительные хрупкие места: `SaveSystem.DeserializeData` ловит ошибку JSON, но `GameData.EnsureDefaults` не является полной schema validation (не все null entries/дубликаты/запредельные значения проверены). Coin — изменяемый int без общей saturating arithmetic (`IslandManager.Coin:87`); долгую экономику и большие rewards нужно проверить на границах, но текущий overflow обычной игры не воспроизведён. Общий `DOTween.KillAll` в `IslandManager.OnDisable:164` затрагивает и persistent-объекты; заменить на target-scoped kill только после проверки переходов/рекламы.

SDK failure paths тоже требуют smoke: `_gpInit.jspre` грузит CDN с fallback; локальный `TemplateData/gp_bundle/gamepush.js` в шаблоне не найден. `GamePushService.InitializationFailed` объявлен, но обработчиков игрового UI не найдено. Игра может продолжать локально, однако понятность недоступной покупки/облака и позднее восстановление не подтверждены. GamePush project/publicToken — клиентская конфигурация; значение токена в этот отчёт не копируется, само наличие public token не объявляется утечкой секрета.

## 8. Quick wins

Это рекомендации для отдельного этапа исправлений, **не выполненные изменения**. «Безопасно» означает малую область воздействия при указанной проверке, а не отсутствие проверки.

| Действие | Ожидаемая отдача | Минимальная проверка |
|---|---|---|
| Явный WebGL max size/compression для 16 UI PNG | Очень большая относительно локальности правки: memory/imported size/loading | Крупнейшая карточка + alpha + new BuildReport |
| Убрать dev-кнопку из списка восстанавливаемого HUD и release prefab test panel | Чистый release UI; устраняет M-05 | Открыть/закрыть все окна, release/development guards |
| Не обновлять скрытый InventoryWindow, coalesce refresh | Убирает частые строки/force layout во время harvest | Сбор, продажа, награда при открытом/закрытом инвентаре |
| Не пересоздавать recipe/animal cards при неизменном контексте | Уменьшает пики открытия и GC | Повторные открытия, смена здания, отсутствие duplicate listeners |
| В refresh-таймерах обновлять только прогресс/изменённые цифры | Меньше allocations и UI invalidation | Изменение языка, upgrade, insufficient resources, выбор рецепта |
| Согласовать EN/RU первый запуск и локализацию названия заказа | Быстрый функциональный выигрыш | Чистые prefs RU/EN и смена языка |
| Убрать подтверждённо ненужные TMP **demo Resources** | Около 2,57 MiB imported в историческом отчёте + меньше stale refs | TMP core/fallback, все окна/emoji и BuildReport diff |
| Проверить исключение AI Inference отдельным изменением manifest/lock | 9,54 MiB imported старого билда, меньше compute warnings | Restore dependencies, compile Editor и WebGL, анализ build assets |
| Закрепить release build flags, сцены и проверку GameReady | Устраняет риск публикации dev-сборки/неполной readiness | Проверка конечного артефакта на площадке |

Сохранения и оплаченные транзакции дают максимальную ценность, но **не считаются безопасным quick win одной строкой**. Их менять небольшими согласованными шагами с regression fixtures и тестами прерывания. Аналогично перенос всех данных на Addressables, переписывание UI или смена input system не входят в quick wins.

## 9. Что лучше не трогать перед релизом

- Идентификаторы предметов, зданий, рецептов, косметики и порядок островов без миграции сохранений.
- Границу отдельного кошелька ресурсов и обычного инвентаря.
- Порядок consume/grant/save одной перестановкой строк без транзакционной модели.
- GamePush callbacks/JS bridges, массовые обновления Unity/URP/SDK и максимальный stripping без браузерной проверки.

- Scene/prefab GUID, `fileID`, instance save IDs, parent/name-based inventory IDs (`Inventory.cs:144`) и списки enum значений. Переименование объекта может затронуть сохранение даже без C#-ошибки.
- Старый Silo, worker compatibility, kitchen migration и legacy order quantities: они реально участвуют в данных/usage.
- Семантику `QuestEvents.OnProgress`/`OnPlayerProgress`/`OnPlayerItemProgress`: автоматический работник и действие игрока не должны случайно стать одинаковыми событиями.
- Разницу production scaled-time и kitchen UTC; изменение «ради единообразия» меняет gameplay, offline production и паузу.
- Rig/animation names, bone remap, FBX scale и границы конфликтующих equip groups косметики.
- Shared materials, shader passes и depth/opaque textures воды без визуального прогона; отключение SSAO и изменение художества должны быть осознанными.
- Mass static flags/batching, collider/layer matrix, Fixed Timestep, две CharacterController.Move и pre/post-swimming checks без измерения и сценариев берега.
- Автоматическое удаление всего `Resources`, весь TMP/ithappy/ProBuilder или классы без GUID usage: часть используется динамически либо нужна Editor-генераторам.
- Полную генерацию UI-fallback «потому что большая»: текущие Kitchen/Production/RewardHub префабы уже содержат `Slot1/LockIcon`, `ProductionCard`, `LayoutV7`, поэтому rebuild всей иерархии условный. Ломать этот compatibility path перед релизом рискованнее, чем добавить validator маркеров.
- Рабочие локальные каталоги `EconomyLogs`, `ProfilerCaptures`, `ArtSource`, `BlenderSource`: их уборка не решает player build size, а может убрать материалы для дальнейшего анализа.

## 10. Пошаговая подготовка к релизу

1. **Зафиксировать входные данные и ожидаемые сценарии.** В отдельной рабочей копии сохранить baseline текущего состояния, отдельно учесть параллельную правку ConstructionSiteMarker. Закрепить Unity6000.3.6f1, manifest/lock, единственный Level01, platform settings. Уточнить целевую площадку, минимальные устройства и дизайн session/daily rewards. В рамках этого аудита checkout/commit не создавались.

2. **Устранить риски потери данных.** Сначала C-01: snapshot/checkpoints, IDBFS durability, обработка cloud result, конфликт/late ready. Затем C-02: idempotent transaction ledger, pending delivery, interrupted consume/reload. Проверить совместимость старого GameData и fail/retry без перезаписи единственной хорошей копии.

3. **Закрыть функциональные High.** Частичный сбор/ограничение мельницы; GameReady после готовности сцены; перепривязка CustomizationManager после reload. Подготовить fixtures legacy islands/kitchen/worker data, не менять positional IDs. Проверить H-06 отдельным fresh import и запретить незамеченные автоматические content changes в release workflow.

4. **Очистить видимый dev-контент и локальные UI ошибки.** TESTING HUD, inactive reward tester, недоступные Level02/03 переходы, RU/EN first launch и обновление локализованных названий. Проверить обычную Release-сборку отдельно от Development: compile guards меняют поведение.

5. **Получить актуальную исходную метрику.** Собрать две отдельные конфигурации: profiling Development для диагностики и настоящий Release для итоговых size/load/performance. Сохранить BuildReport, перечень runtime DLL/assets, build flags, Unity version. Не сравнивать June capture или September10 Development WASM с новым Release как эффект одной правки.

6. **Применить оптимизации с наибольшей отдачей.** 16 PNG → новый build/memory check; затем AI Inference/TMP demo Resources отдельно. Далее GPU A/B: SSAO/HDR/MSAA/shadows/DPR с учётом существующего default scale0,75 и вида воды. Для CPU — скрытый inventory refresh, UI card reuse и dirty fields. После каждого изменения сравнивать соответствующую метрику, а не запускать все возможные тесты без причины.

7. **Проверить полную игровую петлю и позднюю игру.** Добыча→строительство→производство→торговля→улучшения; фермы/работники/AutoSell; животные; рыбалка; основные/ежедневные квесты; награды и косметика. Отдельно full inventory, длительная очередь мельницы, 8 работников, переходы через берег, долгие игровые сессии и reload.

8. **Прогнать матрицу WebGL на целевой площадке.** Cold/warm load, slow network/SDK failure, Chrome/Firefox и целевой Safari/iOS/Android по аудитории, мышь/клавиатура/touch, focus/ads/оверлеи, storage/cache, реальные sandbox purchase/rewarded flows. Dashboard конфигурация tags, поля `progress`, лимиты поля, product types, leaderboard и GameReady не проверены доступом к аккаунту и требуют этого шага.

9. **Собрать и проверить конечный артефакт публикации.** Development off, согласованный stripping/code optimization, gzip/Brotli headers, MIME, cache invalidation, корректный архив из build hook. Проверять фактический ZIP/hosting contents, не только кнопку Build Success. Не включать лишние сцены ради обхода broken navigation.

10. **Принять решение о релизе по проверяемым критериям.** Нет воспроизводимой потери оплаченной награды/прогресса; нет блокировки производственного склада; save fixtures мигрируют; UI не показывает dev controls; readiness/ads/payments работают на площадке; измеренные frame time, peak memory, размер и время первого старта укладываются в выбранные бюджеты. Оставшиеся Medium/Low вне релизной петли оформить как backlog с указанным риском. Большие рефакторинги из раздела4 планировать после стабильного релиза.

### Что уже проверено и что остаётся недоказанным

**Проверено статически:** состав проекта и enabled scene list; активные ссылки URP/GraphicsManager; вызывающие пути ключевых систем; ID-уникальность предметов/рецептов/зданий; GUID-граф с package metadata; реальные Resources roots; bytes-дубликаты; конфигурация dev UI и overrides Level01; GamePush extern/export соответствие; historical BuildReport и его flags; наличие/расположение тестов.

**Не заявляется проверенным:** успешная сборка текущего дерева, отсутствие всех runtime exceptions, визуальная корректность каждого ассета/шейдера/анимации, звучание всего аудио, работа dashboard/платёжного провайдера, реальная долговечность сохранений в браузере, FPS/Alloc/frame/peak RAM на целевых устройствах, полный финальный build dependency manifest. Эти ограничения не отменяют подтверждённых кодовых дефектов; они определяют следующий этап, а не повод удалять ассеты по предположению.

**Изменения аудита:** только `RELEASE_AUDIT.md`. Код/настройки/сцены/ассеты инструментами аудита не редактировались. Обнаруженная внешняя правка ConstructionSiteMarker сохранена как есть. Commit/push не выполнялись.
