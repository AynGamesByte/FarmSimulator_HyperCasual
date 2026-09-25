# Аудит Unity-проекта на предмет рефакторинга

Дата проверки: 25 сентября 2026 года.

## Цель и границы

Аудит выполнен по текущему состоянию репозитория с учётом `AGENTS.md`,
`.agent/STATE.md`, `RELEASE_AUDIT.md`, `ECONOMY_AUDIT.md`,
`GAMEPUSH_RELEASE_AUDIT.md` и связанных технических заметок.

Ничего в игровом коде, сценах, prefab, asset и настройках не изменялось.
Единственный созданный файл — этот отчёт. Коммиты, push, ветки и destructive
Git-команды не выполнялись.

Проверка была статической. Unity Editor, WebGL build и hosted-сценарии не
запускались. Поэтому в документе отдельно отмечены:

- подтверждённые по коду проблемы;
- архитектурные риски, для которых нужен runtime-сценарий;
- большие изменения, которые перед релизом делать не следует.

Предыдущие аудиты использовались как контекст, но их выводы не копировались
автоматически. Проблемы, уже исправленные в текущем коде, повторно не заведены,
если от них не остался самостоятельный архитектурный риск.

## Шкала приоритетов и масштаба

- **P0** — подтверждённый риск релизного lifecycle или состояния; исправлять до
  публикации.
- **P1** — высокая отдача и реальный риск багов/потери данных; выполнять до
  релиза только если изменение можно изолировать и проверить.
- **P2** — полезная структурная работа после релиза.
- **P3** — cleanup, который не должен конкурировать с релизными задачами.

Масштаб:

- **S** — 1–2 файла, обычно до одного рабочего дня;
- **M** — несколько связанных классов, ориентировочно 2–5 дней с проверками;
- **L** — много call sites, сцены/prefab или save/runtime-контракты; неделя и
  более либо отдельная серия задач.

Риск оценивает вероятность сломать текущее поведение, а не серьёзность самой
находки.

## Краткая карта текущей архитектуры

- В build включена одна gameplay-сцена: `Assets/FarmingIsland/Scenes/Level01.unity`.
- В `Assets/FarmingIsland/Scripts` находится 243 C#-файла проекта. Собственной
  runtime/test asmdef для gameplay-кода нет; код собирается в `Assembly-CSharp`.
- `IslandManager` одновременно является корнем сцены, кошельком core resources,
  координатором локального/cloud save и resolver конфликтов.
- Сценовые системы добавляют своё состояние в общий `GameData` через ссылки на
  progress DTO и событие `IslandManager.OnSaveGame`.
- `GamePushService` — единый persistent-фасад SDK для рекламы, payments, cloud,
  lifecycle, sounds и social overlays.
- `AudioManager`, `GraphicsManager`, `ExperienceManager`, `PerkManager`,
  `ResourceDiscoveryManager`, `CustomizationManager` и `GamePushService`
  переживают перезагрузку сцены и затем по-разному перепривязываются к новым
  сценовым объектам.
- Контент хранится одновременно в ScriptableObject/Resources, сериализованных
  полях сцены, статических каталогах и нескольких hardcoded-списках доступности.
- UI частично авторится в prefab, но многие окна умеют заново строить всю
  иерархию в runtime.

Главный вывод: проект не нуждается в общей архитектурной переписи. Наибольшую
пользу дадут точечное введение ownership для паузы/модальных состояний,
валидация контрактов данных и постепенное удаление runtime-fallback после
релиза. Замена всех singleton, перенос всех данных в один каталог или полная
перепись UI сейчас неоправданны.

## Сводка находок

| ID | Приоритет | Находка | Риск изменения | Масштаб |
|---|---:|---|---|---:|
| R01 | P0 | Пауза имеет один snapshot и не различает владельцев | Средний | M |
| R02 | P1 | HUD, joystick и управление имеют много независимых владельцев | Средний/высокий | M–L |
| R03 | P1 | Часть save identity зависит от имени и parent объекта | Высокий для миграции | S + M |
| R04 | P1 | Груз работника сохраняется в двух местах | Средний/высокий | M |
| R05 | P1 | Расход ресурсов не атомарен, контракт recipe шире реализации | Средний | S + M |
| R06 | P1 | Доступность контента определяется противоречащими списками | Низкий/средний | S–M |
| R07 | P2 | Большие UI-классы дублируют runtime-authoring | Высокий | L |
| R08 | P2 | Runtime сам «чинит» отсутствующую топологию сцены | Средний | M |
| R09 | P2 | `GamePushService` объединяет слишком много подсистем | Высокий | L |
| R10 | P2 | `IslandManager` объединяет мир, save, cloud и conflict policy | Высокий | L |
| R11 | P2 | `PlayerController` и `ResourceNode` перегружены состояниями | Высокий | L |
| R12 | P2 | Persistent singleton и static events имеют разные lifecycle-правила | Высокий | M–L |
| R13 | P2 | В проекте несколько несовместимых источников времени | Средний | M |
| R14 | P2 | Локализация имеет несколько параллельных источников истины | Средний | M–L |
| R15 | P3 | Legacy worker/pool код остаётся в активных runtime-классах | Средний | M |

## Подробные находки

### R01 — P0. Пауза имеет один snapshot и не различает владельцев

**Файлы/классы**

- `Assets/FarmingIsland/Scripts/Integrations/GamePush/GamePushService.cs`
  (`HandlePlatformPause`, `HandlePlatformResume`,
  `HandleAdvertisementStart`, `HandleAdClose`,
  `HandleInterstitialClose`, `PauseGame`, `ResumeGame`).

**Проблема**

Сервис хранит один `pausedByService`, один `previousTimeScale` и один
`previousAudioPause`. Первый источник ставит паузу, но закрытие любого другого
источника вызывает общий `ResumeGame()` и восстанавливает игру независимо от
того, осталась ли активна исходная причина.

Подтверждённый по коду сценарий: platform pause активен, затем начинается
реклама, после чего приходит один из resume/close callbacks. Первый закрывшийся
источник снимает общую паузу. Счётчик `activeAdvertisementCount` защищает только
`GameplayStart/GameplayStop`, но не `Time.timeScale` и `AudioListener.pause`.

Есть дополнительная тонкость: fullscreen имеет и глобальный
`GP_Ads.OnFullscreenClose`, и callback конкретного `ShowFullscreen`.
Editor-simulation явно вызывает оба обработчика. Простая замена bool на общий
integer reference count без idempotent token создаст двойной release.

Payments и social overlays сейчас участвуют в gameplay lifecycle, но не в том
же механизме Unity-паузы. То есть «игра не считается активной» и «симуляция
действительно остановлена» являются двумя разными агрегатами без явного
контракта.

**Как рефакторить**

Внутри существующего сервиса ввести небольшой `PauseArbiter`:

- причины `Platform`, `ApplicationFocus`, `Advertisement`, `Payment`,
  `SocialOverlay`, при необходимости `ManualMenu`;
- `Acquire(reason, ownerToken)` и idempotent `Release(ownerToken)`;
- snapshot внешних `timeScale/audioPause` только при первом acquire;
- восстановление только после снятия последнего token;
- защита от повторного close callback и диагностическое предупреждение при
  release неизвестного token;
- отдельный агрегат для GamePush gameplay lifecycle, но с одной документированной
  функцией вычисления состояния.

Публичный API `GamePushService` менять не нужно.

**Риск и масштаб**

- Риск: **средний**, потому что затрагиваются SDK callbacks и порядок событий.
- Масштаб: **M**, 1 основной файл плюс focused tests/debug harness.
- Срок: **до релиза**.
- Обязательная проверка: platform pause + rewarded, platform pause + fullscreen,
  двойной fullscreen-close, payment поверх modal window, потеря/возврат focus.

### R02 — P1. HUD, joystick и управление имеют много независимых владельцев

**Файлы/классы**

- `Assets/FarmingIsland/Scripts/UI/Core/UIManager.cs` (`ToggleHUD`,
  `SetActiveJoystick`, `ReleaseJoystick`);
- `Assets/FarmingIsland/Scripts/UI/GameFeel/ScaleVisibility.cs`
  (`WindowScaleAnimation`);
- `Orders/OrderBoard.cs`, `Production/KitchenBuilding.cs`,
  `Farming/FarmWorkerHouse.cs`, `Animals/AnimalHabitat.cs`,
  `Traps/TrapBuilding.cs`, `Tools/ToolWorkshopTrigger.cs`;
- `Customization/CustomizationManager.cs`, `Fishing/FishingSpot.cs`,
  `Island/Props/Stall.cs`, `Island/Props/SpecialGoodsShop.cs`,
  `Island/Props/FruitTree.cs`, `UI/Minimap/Minimap.cs` и переходы Dock/ATC.

**Проблема**

Не менее двенадцати систем напрямую выполняют одинаковую последовательность:

1. `player.IsControllable = false`;
2. release/disable joystick;
3. `ToggleHUD(false)`;
4. при закрытии безусловно включают всё обратно.

`UIManager.ToggleHUD` умеет запомнить исходную видимость элементов, но имеет
только один snapshot и не считает владельцев. Поэтому вложенное окно, overlay,
scene transition или два почти одновременных flow могут закрыться не в том
порядке и преждевременно включить управление/HUD.

`WindowScaleAnimation` уже централизует видимость blocking UI для GamePush
lifecycle, но не является владельцем player control/HUD. В результате есть два
частично пересекающихся механизма модальности.

**Как рефакторить**

Добавить один `GameplayModalCoordinator`/`ModalLease`:

- владелец получает token на блокировку control/HUD/joystick;
- первый token сохраняет исходное состояние, последний его восстанавливает;
- повторное закрытие одного окна безопасно;
- уничтожение owner очищает только его token;
- уведомление GamePush о blocking UI производится из того же состояния, а не
  отдельной ручной веткой.

Мигрировать call sites небольшими группами. Не делать общий базовый класс для
всех окон: окна имеют разные жизненные циклы, а нужен только общий ownership.

**Риск и масштаб**

- Риск: **средний/высокий** из-за большого числа close/disable/scene-unload
  путей.
- Масштаб: **M–L**, ориентировочно 10–15 call sites.
- До релиза безопасно менять только воспроизводимые конфликтующие flow с
  отдельной матрицей проверок. Массовую миграцию лучше завершить после релиза.

### R03 — P1. Часть save identity зависит от имени объекта

**Файлы/классы**

- `Assets/FarmingIsland/Scripts/Inventories/Inventory.cs`;
- `Assets/FarmingIsland/Scripts/Farming/Silo.cs`;
- fallback в `Buildings/BuildSite.cs`, `Production/ProductionBuilding.cs`,
  `Production/KitchenBuilding.cs`, `Island/Props/PassiveResourceProducer.cs`,
  `Traps/TrapBuilding.cs`, `Farming/FarmWorkerHouse.cs`.

**Проблема**

`Inventory` и `Silo` строят ключ как `gameObject.name + parent.name`.
Некоторые другие persistent-компоненты при пустом ID возвращают
`gameObject.name`. Переименование, переподчинение или повторное использование
prefab может создать новый ключ и оставить старые данные сиротами.

В текущем `Level01` сериализованные `siteId`, `productionId` и `producerId`
заполнены, поэтому непосредственный риск для этих объектов снижен. Но inventory
и silo всё ещё используют имя как штатный контракт, а не только аварийный
fallback.

**Как рефакторить**

Два этапа:

1. До релиза — editor/build validator, который проверяет пустые и дублирующиеся
   persistent ID и сохраняет manifest текущих ключей для regression review.
2. После релиза — явный сериализованный stable ID для inventory/silo и список
   legacy aliases. Load сначала ищет новый ID, затем alias и один раз переносит
   данные без удаления старого поля до окончания migration window.

Не генерировать новые GUID во время runtime и не менять существующие save keys
без миграции.

**Риск и масштаб**

- Validator: риск **низкий**, масштаб **S**.
- Миграция ключей: риск **высокий**, масштаб **M** из-за старых local/cloud save.
- До релиза рекомендуется только validator и snapshot ключей.

### R04 — P1. Груз работника сохраняется в двух местах

**Файлы/классы**

- `Assets/FarmingIsland/Scripts/Farming/FarmWorkerHouse.cs`;
- `Assets/FarmingIsland/Scripts/Farming/Farmer.cs`;
- `Assets/FarmingIsland/Scripts/Inventories/Inventory.cs`;
- `Assets/FarmingIsland/Scripts/Data/GameData.cs`
  (`FarmWorkerHouseProgressData.CarriedAmount`, `InventoryDatabase`).

**Проблема**

Количество переносимого урожая записывается одновременно:

- в `FarmWorkerHouseProgressData.CarriedAmount`;
- в обычный `InventoryData` созданного `Farmer`.

При spawn домик добавляет `CarriedAmount` в inventory работника. После этого
`Inventory.Start()` вычисляет name-based ID и может заменить `Items` содержимым
`InventoryDatabase`. Результат зависит от порядка Unity lifecycle и наличия
старой записи. Два источника могут дать rollback, повторное восстановление или
неочевидную миграцию после переименования worker.

**Как рефакторить**

Выбрать один authoritative источник. Наиболее простой вариант для текущей
модели — `CarriedAmount`, а inventory работника сделать runtime-only через
явный `InventoryPersistenceMode.Transient`. Альтернатива допустима, но тогда
поле `CarriedAmount` должно стать только legacy migration input.

Нужна одноразовая reconciliation policy для старых save и fixtures минимум для
состояний: worker в пути с грузом, worker дома, старый silo worker и save без
одной из двух записей.

**Риск и масштаб**

- Риск: **средний/высокий**, потому что затрагивается сохранённый прогресс.
- Масштаб: **M**, 3–4 файла плюс migration tests.
- Перед релизом лучше сначала воспроизвести load/save mid-carry на старых
  fixtures; менять источник истины без fixtures не следует.

### R05 — P1. Расход ресурсов не атомарен, а recipe-контракт шире реализации

**Файлы/классы**

- `Assets/FarmingIsland/Scripts/Production/ProductionRecipeData.cs`;
- `Assets/FarmingIsland/Scripts/Production/ProductionBuilding.cs`;
- `Assets/FarmingIsland/Scripts/Production/KitchenBuilding.cs`;
- `Assets/FarmingIsland/Scripts/Buildings/BuildingManager.cs`;
- `Assets/FarmingIsland/Scripts/Buildings/BuildingCost.cs`;
- `Assets/FarmingIsland/Scripts/Perks/UpgradeCostUtility.cs`.

**Проблема**

`HasEnough...` проверяет строки затрат независимо, а `Spend...` затем списывает
их по одной. Если один item/coins повторится двумя строками, каждая проверка
может пройти отдельно, первое списание выполнится, второе — отказать, а caller
продолжит выдачу build/upgrade. Возврата уже списанного нет.

`ProductionRecipeData` объявляет списки outputs, умеет рисовать несколько
результатов и проверять их, но `ProductionBuilding`, `KitchenBuilding` и save
модель работают через `FirstOutput` и одно `RemainingOutputAmount`. Это ложный
контракт для будущего контента.

Текущие 73 recipe asset статически проверены: у всех ровно один output и нет
повторяющихся input/output GUID. Поэтому multi-output сейчас не является
активным багом, но интерфейс позволяет случайно создать несовместимый asset.

**Как рефакторить**

До релиза добавить editor validator:

- ровно один valid output, пока save/runtime не поддерживают больше;
- уникальные item ID внутри input/output/cost list;
- отсутствие пустых ID, отрицательных/нулевых amount и duplicate coins rows.

После релиза ввести небольшой `ResourceTransaction`: агрегировать delta по
currency/item ID, один раз валидировать весь набор и только затем commit.
Использовать его в building, upgrades и production. Multi-output либо честно
реализовать вместе с новой save-моделью, либо сузить публичный контракт до
одного output.

**Риск и масштаб**

- Validator: риск **низкий**, масштаб **S**.
- Общая transaction-модель: риск **средний**, масштаб **M**.
- Полная multi-output поддержка: риск **высокий**, отдельная задача после
  релиза.

### R06 — P1. Доступность контента определяется противоречащими списками

**Файлы/классы**

- `Assets/FarmingIsland/Scripts/Production/KitchenRecipeAvailability.cs`;
- `Assets/FarmingIsland/Scripts/Orders/OrderBoard.cs`;
- `Assets/FarmingIsland/Scripts/DailyQuests/DailyQuestCatalog.cs`;
- `Assets/FarmingIsland/Scripts/DailyQuests/DailyQuestManager.cs`;
- `Assets/FarmingIsland/Prefabs/Islands/Bridge02.prefab` и `Bridge03.prefab`.

**Проблема**

`KitchenRecipeAvailability` прямо помечен как temporary Level01 list и требует
ручного удаления ID после появления источника. В blacklist всё ещё находятся
`Catfish`, `Grouper`, `Butterflyfish` и `Clownfish`, хотя соответствующие fish
prefab уже подключены к `Bridge02/Bridge03`, а `DailyQuestCatalog` предлагает
quests для их сбора.

Тот же blacklist используется `OrderBoard`, поэтому временное решение влияет
не только на кухню. Параллельно `OrderBoard` вычисляет доступность через
Resources, discovery, активные `Farm`/`Animal` и hardcoded `kitchen_01`, а
`DailyQuestManager` содержит ещё семь hardcoded site ID для economic stage.
Добавление нового контента требует помнить несколько несвязанных мест.

**Как рефакторить**

Сначала принять release-решение по четырём рыбам: должны ли их рецепты/заказы
становиться доступны по открытию острова, по первой находке или сразу. Затем:

- убрать подтверждённо устаревшие ID либо заменить blacklist на
  `ContentAvailabilityResolver`;
- хранить у content entry источник/unlock condition/category, но продолжать
  ссылаться на существующие Item/Recipe ScriptableObject;
- дать kitchen, orders и daily quests один и тот же read-only ответ о
  доступности;
- добавить validator: quest/recipe не должен ссылаться на permanently
  unreachable item.

Не нужно переносить цены, рецепты и все настройки в новый гигантский
`EconomyManager`: нужен только общий metadata/availability слой.

**Риск и масштаб**

- Исправление подтверждённых ID: риск **низкий/средний**, масштаб **S**, но
  требуется gameplay-проверка порядка unlock.
- Общий resolver: риск **средний**, масштаб **M**.
- Release-решение и validator полезно закрыть до публикации.

### R07 — P2. Большие UI-классы дублируют runtime-authoring

**Файлы/классы**

Наиболее крупные:

- `UI/Production/KitchenWindow.cs` — 2401 строка;
- `UI/Farming/WorkerHouseWindow.cs` — 1970;
- `UI/Rewards/RewardHubWindow.cs` — 1472;
- `UI/Merchant/MerchantWindow.cs` — 1414;
- `UI/Animal/AnimalHabitatWindow.cs` — 1412;
- `UI/Traps/TrapWindow.cs` — 1369;
- `UI/Production/ProductionWindow.cs` + `.Upgrades.cs` — 2157 суммарно;
- `UI/Tools/WorkbenchWindow.cs` — 1216.

Всего 13 UI-файлов имеют собственные `BuildRuntimeUi`, и 13 отдельно
реализуют `CreatePanel` вместе с похожими `CreateButton`, `CreateText`,
`CreateImage`, цветами, font/icon resolution и editor rebuild.

**Проблема**

Один класс одновременно:

- строит визуальное дерево;
- ищет ссылки по строковым transform paths;
- хранит style constants;
- подписывает buttons/events;
- выполняет gameplay transaction;
- обновляет timer/localization/state.

Несколько окон определяют «актуальность» prefab по одному marker/path и при
несовпадении уничтожают/переименовывают дочернее дерево и создают другое.
`KitchenWindow` в fallback использует `DestroyImmediate` без runtime-ветки.
Такой fallback скрывает сломанный или устаревший prefab и может показать в
build интерфейс, отличный от проверенного в Editor.

Текущие release-prefab выглядят уже собранными, поэтому fallback в основном
дремлющий. Удалять его прямо перед релизом без prefab validation нельзя.

**Как рефакторить**

1. Сначала editor/build validation обязательных ссылок и layout marker.
2. Затем сделать prefab единственным runtime source of truth: missing reference
   должна давать понятную ошибку и отключать окно, а не строить новый экран.
3. Оставить generator только в `Editor`-коде. `SettingsWindow` уже близок к
   этому шаблону: runtime требует serialized references, builder закрыт
   `UNITY_EDITOR`.
4. После удаления authoring-кода разделить только самые большие окна на
   `View` (serialized refs), presenter/controller и маленькие row/slot views.

Не вводить общий наследуемый `BaseWindow` с десятками hooks. Повторяется
authoring/ownership, а не вся бизнес-логика окон.

**Риск и масштаб**

- Validator: риск **низкий**, масштаб **S–M**.
- Удаление fallback и разделение окон: риск **высокий**, масштаб **L**.
- Основную работу отложить после релиза; до релиза достаточно validation.

### R08 — P2. Runtime сам создаёт отсутствующую топологию сцены

**Файлы/классы**

- `Assets/FarmingIsland/Scripts/Animals/AnimalHabitat.cs`
  (`EnsureRuntimeHabitats`);
- `Assets/FarmingIsland/Scripts/Production/KitchenBuilding.cs`
  (`EnsureKitchenTrigger`);
- `Assets/FarmingIsland/Scripts/Tools/ToolWorkshopTrigger.cs`
  (`EnsureWorkshopTrigger`);
- `Assets/FarmingIsland/Scripts/UI/Perks/PerkUiBootstrap.cs`.

**Проблема**

После загрузки сцены код сканирует Resources и все `BuildSite`, затем при
отсутствующей настройке создаёт GameObject, collider, component или UI window с
hardcoded ID, position и size. Ошибка authoring не видна при приёмке как ошибка:
игра молча создаёт приблизительный runtime-вариант.

В текущем `Level01` уже сериализованы один `KitchenBuilding`, один
`ToolWorkshopTrigger` и три `AnimalHabitat`. Значит, auto-healing не является
нормальным путём для release scene и в основном увеличивает число источников
истины.

**Как рефакторить**

- Перенести проверку наличия component/config/collider в editor validator.
- Сохранить setup command как явный Editor tool для новых сцен.
- После одного релизного цикла и проверки prefab/scene удалить production
  auto-creation или оставить только development-only diagnostic без mutation.
- Для Perk UI выбрать один authored owner, а не использовать duplicate scene
  instance как источник ссылок.

**Риск и масштаб**

- Риск: **средний**, потому что fallback может неожиданно обслуживать старые
  выключенные сцены.
- Масштаб: **M**.
- До релиза — только validator; удаление fallback после релиза.

### R09 — P2. `GamePushService` объединяет слишком много подсистем

**Файлы/классы**

- `Assets/FarmingIsland/Scripts/Integrations/GamePush/GamePushService.cs` —
  1882 строки.

**Проблема**

Один persistent MonoBehaviour отвечает за:

- SDK bootstrap/GameReady;
- fullscreen/rewarded и timer policy;
- Unity pause и GamePush gameplay lifecycle;
- sounds;
- product catalog, permanent и consumable IAP/recovery;
- achievements, leaderboard и chat;
- cloud field, sync queue, player ID и server time;
- editor simulation/debug buttons.

Это повышает риск связанного изменения: ad callback влияет на pause и
lifecycle, payment callback — на global lock и entitlement/save, scene reload —
на cloud и gameplay signal. Большое число bool/counters является симптомом
неявной state machine.

**Как рефакторить**

Сохранить `GamePushService` как публичный facade, чтобы не менять gameplay call
sites, и постепенно вынести внутренние plain-C# collaborators:

1. `PauseArbiter` — отдельная дорелизная задача R01;
2. `GamePushAdsController`;
3. `GamePushPaymentsController`;
4. `GamePushPlayerSync`;
5. `GamePushLifecycleController`.

Подписка/отписка SDK должна оставаться в одном composition root, а каждый
callback должен передаваться ровно одному владельцу. Debug UI лучше вынести в
development-only component.

**Риск и масштаб**

- Риск: **высокий** из-за монетизации и cloud callbacks.
- Масштаб: **L**, выполнять серией небольших изменений после релиза.
- Перед релизом делать только R01 и не менять внешний facade.

### R10 — P2. `IslandManager` объединяет мир, save, cloud и conflict policy

**Файлы/классы**

- `Assets/FarmingIsland/Scripts/Island/IslandManager.cs` — 1528 строк;
- `Assets/FarmingIsland/Scripts/Data/GameData.cs` — 1047 строк;
- `Assets/FarmingIsland/Scripts/Data/SaveSystem.cs`;
- все подписчики `IslandManager.OnSaveGame`.

**Проблема**

`IslandManager` управляет островами/grid/purchasers, core-resource wallet,
создаёт/загружает почти все progress DTO, запускает autosave/checkpoint,
собирает mutable snapshot через event, пишет local save, инициирует cloud sync,
выбирает local/cloud winner, обновляет identity и перезагружает сцену.

Из-за push-события полнота snapshot зависит от состава и lifecycle подписчиков.
Conflict ranking, local durability и Unity scene management нельзя проверить
отдельно. `OnDisable` дополнительно вызывает глобальный `DOTween.KillAll()`,
поэтому выключение одного manager уничтожает tweens, которыми он не владеет.

`GameData` одновременно содержит текущие DTO и legacy-поля: например
`IslandUnlocks` вместе с `UnlockedIslands`, `BuiltSiteIds` вместе с `Sites`,
production и kitchen state в одном DTO. Эти поля нужны для совместимости и не
должны удаляться как обычный cleanup.

**Как рефакторить**

Без изменения JSON-контракта:

1. вынести чистый `SaveConflictResolver` и зафиксировать текущую policy тестами;
2. вынести `SaveCoordinator`, который получает готовый snapshot и отвечает за
   checkpoint/local atomic write;
3. вынести cloud adapter/reconciliation;
4. оставить `IslandManager` facade для старых call sites;
5. заменить `DOTween.KillAll()` на уничтожение только owned tween/coroutine;
6. позднее добавить явный migration pipeline по `SaveVersion`, но продолжать
   читать legacy fields в заявленном окне совместимости.

Просто разнести DTO по файлам можно для навигации, но само по себе это почти не
снижает риск и не является приоритетным рефакторингом.

**Риск и масштаб**

- Чистый resolver + tests: риск **низкий/средний**, масштаб **S–M**.
- Полная декомпозиция save/cloud: риск **высокий**, масштаб **L**.
- Не менять schema/ID и не удалять legacy fields перед релизом.

### R11 — P2. `PlayerController` и `ResourceNode` перегружены состояниями

**Файлы/классы**

- `Assets/FarmingIsland/Scripts/Core/PlayerController.cs` — 1087 строк;
- `Assets/FarmingIsland/Scripts/Tools/ResourceNode.cs` — 890 строк.

**Проблема**

`PlayerController.Update` сочетает locomotion, jump/gravity, swimming,
input/UI guard, farm action, tool presentation, resource animation callbacks,
fishing, visibility, footstep audio и IK. Water collider ищется по строке
`GameObject.Find("Water")`.

`ResourceNode` одновременно владеет global gather claims, input polling,
inventory/capacity, durability/respawn, partial recovery, tool animation и
специальной spring/section feedback для trees/rocks.

Добавление нового action/tool повышает число комбинаций состояний: farming,
gathering, swimming и fishing должны взаимно корректно выключать tools,
animator layers, audio и callbacks.

**Как рефакторить**

После релиза, без переписи движения:

- выделить явный `PlayerActionState`/coordinator для mutually exclusive actions;
- вынести water probe/swim presentation из основного input loop;
- передавать collider/layer через serialized reference/provider вместо имени;
- в `ResourceNode` отделить gather/durability model от tree/rock feedback;
- сохранить текущий MonoBehaviour API как adapter, пока все call sites не
  мигрированы.

Не переносить controller целиком на новую input/physics архитектуру ради этого
аудита.

**Риск и масштаб**

- Риск: **высокий**, так как меняются frame loop, animation events и physics.
- Масштаб: **L**.
- Отложить после релиза и выполнять только с gameplay regression matrix.

### R12 — P2. Persistent singleton и static events имеют разные lifecycle-правила

**Файлы/классы**

- singleton managers: `IslandManager`, `BuildingManager`, `UIManager`,
  `AudioManager`, `GraphicsManager`, `LocalizationManager`,
  `ExperienceManager`, `PerkManager`, `ResourceDiscoveryManager`,
  `CustomizationManager`, `GamePushService`, `GameFeelManager`,
  `RewardPresentationManager`, legacy `PoolManager`;
- persistent rebind: `ExperienceManager.cs`, `PerkManager.cs`,
  `ResourceDiscoveryManager.cs`, `CustomizationManager.cs`;
- static events: `Quests/QuestEvents.cs`, `LocalizationManager.cs`,
  `Tools/ToolProgression.cs`, `Tools/SpecialGoodsProgression.cs`.

**Проблема**

Само наличие singleton здесь не является ошибкой. Риск в неодинаковом
lifecycle:

- одни managers auto-bootstrap до сцены;
- другие находятся в сцене;
- persistent managers ждут новый `IslandManager` coroutine;
- `CustomizationManager` забирает serialized references из уничтожаемого
  duplicate instance;
- часть static registries имеет `SubsystemRegistration` reset, а перечисленные
  event buses — нет.

Текущие rebind исправления выглядят осознанными, поэтому массовая замена на DI
перед релизом не окупится. Но следующий persistent manager увеличит число
особых правил и риски при cloud scene reload/Enter Play Mode без domain reload.

**Как рефакторить**

- До релиза можно добавить маленькие `SubsystemRegistration` resets для чистых
  static event buses и editor tests на повторный play/reload.
- После релиза ввести один `GameSessionContext` или общий scene-bind protocol:
  `Bind(SceneServices)` / `Unbind()`, с сохранением текущих `Instance` как
  compatibility facade.
- Всегда хранить фактический publisher, на который подписались, и отписываться
  именно от него.
- Не добавлять service locator поверх существующих singleton: это только
  переименует глобальную зависимость.

**Риск и масштаб**

- Static reset: риск **низкий**, масштаб **S**.
- Унификация persistent lifecycle: риск **высокий**, масштаб **M–L**.
- Основную работу отложить после релиза.

### R13 — P2. Несколько несовместимых источников времени

**Файлы/классы**

- `DailyRewards/DailyLoginManager.cs`;
- `DailyQuests/DailyQuestManager.cs`;
- `PlaytimeRewards/PlaytimeRewardManager.cs`;
- `Orders/OrderBoard.cs`, `Production/KitchenBuilding.cs`,
  `Island/Props/PassiveResourceProducer.cs`, `Traps/TrapBuilding.cs`;
- `Integrations/GamePush/GamePushService.cs` (`TryGetServerUtcTicks`).

**Проблема**

Daily systems строят day key через локальный `DateTime.Now`, offline production
и orders используют `DateTime.UtcNow`, а save-conflict уже умеет получать
GamePush server time. Изменение timezone/часов может по-разному влиять на daily
login, quests, playtime reward и offline timers.

Это несколько источников истины не только технически, но и продуктово: нигде
не определено, какой timezone задаёт «игровой день» и что происходит offline.

**Как рефакторить**

Ввести один `GameClock` с тремя явными операциями:

- trusted UTC now (server при наличии);
- offline fallback с маркировкой trust level;
- единый `GetDayKey()` с зафиксированным timezone policy.

Миграция day key должна исключить повторную выдачу награды. Timer systems можно
переводить отдельно от daily systems.

**Риск и масштаб**

- Риск: **средний** из-за reset boundaries и наград.
- Масштаб: **M**.
- Лучше выполнять после релиза либо как отдельную релизную задачу с fixtures на
  смену timezone/часов/offline.

### R14 — P2. Локализация имеет несколько источников истины

**Файлы/классы**

- `Localization/LocalizationManager.cs`;
- `Localization/LocalizationTable.cs`;
- `Localization/LocalizationDefaults.cs` — 508 строк;
- `Localization/LocalizedString.cs`, `Localization/LocalizedText.cs`;
- localized поля Item/Recipe/Config assets и hardcoded fallback text в UI и
  `DailyQuestCatalog`.

**Проблема**

Lookup идёт через optional `LocalizationTable`, затем builtin defaults, затем
fallback вызывающего кода. При этом в `Level01` поле `table` пустое, а многие
assets содержат собственные RU/EN значения. Один текст может иметь до трёх
авторитетных вариантов, и поведение missing key зависит от конкретного caller.

Это не требует срочной миграции: текущая fallback-схема обеспечивает
устойчивость. Но массовое добавление контента будет увеличивать дублирование,
расхождения переводов и ручные правки кода.

**Как рефакторить**

- Сначала validator duplicate/missing keys, format placeholders и пустых RU/EN.
- Выбрать один canonical table для UI/system text.
- Сохранить `LocalizedString` в content assets там, где текст действительно
  принадлежит asset.
- `LocalizationDefaults` оставить bootstrap/fallback или генерировать из
  canonical table, но не редактировать параллельно вручную.
- Переносить строки постепенно по feature, без одного большого diff.

**Риск и масштаб**

- Validator: риск **низкий**, масштаб **S–M**.
- Полная унификация: риск **средний**, масштаб **M–L**.
- После релиза; до релиза достаточно отчёта missing/duplicate keys.

### R15 — P3. Legacy worker/pool код остаётся в активных runtime-классах

**Файлы/классы**

- `Assets/FarmingIsland/Scripts/Farming/Silo.cs` — 696 строк;
- `Assets/FarmingIsland/Scripts/Farming/Farmer.cs`;
- `Assets/FarmingIsland/Scripts/Core/PoolManager.cs`;
- legacy DTO в `GameData.cs`.

**Проблема**

`Silo` всё ещё содержит старый farmer database, routes, spawn и upgrade flow,
хотя `enableLegacyWorkerSystem` по умолчанию выключен, а release silo prefab
имеет пустые `farms`. `Farmer` поддерживает две модели владельца:
`legacyData` и `FarmWorkerHouse`.

`PoolManager` больше не управляет gameplay pool и фактически только задаёт
DOTween capacity, но сохраняет lazy singleton и сценовые экземпляры. Такой
дремлющий код увеличивает поверхность изменений и затрудняет понимание того,
какой путь действительно production.

Удалить его сразу нельзя: legacy save/prefab/выключенные сцены могут всё ещё
содержать ссылки.

**Как рефакторить**

- После release telemetry/compatibility window отделить legacy worker adapter
  от активного `Silo` и оставить только чтение/migration старых полей.
- После подтверждения отсутствия legacy routes удалить вторую ветку из
  `Farmer`.
- Перенести DOTween capacity в явный bootstrap/settings owner и затем удалить
  dormant `PoolManager` из активной сцены.
- Старые DTO удалять только вместе с повышением save version и миграцией.

**Риск и масштаб**

- Риск: **средний**, прежде всего из-за старых save и prefab references.
- Масштаб: **M**.
- Приоритет **P3**, только после релиза.

## Большие классы: что действительно стоит делить

Размер сам по себе не является основанием для рефакторинга. Практический
порядок такой:

| Класс | Почему делить | Когда |
|---|---|---|
| `GamePushService` | Несвязанные SDK state machines и callbacks | После R01, затем после релиза |
| `IslandManager` | World state смешан с local/cloud persistence | Pure resolver можно отдельно; остальное после релиза |
| Большие UI windows | Runtime authoring смешан с view и transactions | После prefab validation и релиза |
| `PlayerController` | Несколько mutually exclusive action states | После релиза, без смены physics/input stack |
| `ResourceNode` | Domain gather смешан с разной visual feedback | После релиза |
| `KitchenBuilding` | Bootstrap, queue, offline time, upgrades, save и UI acquisition | После стабилизации production transaction |
| `GameData` | Много DTO и legacy schema | Не делить ради LOC; сначала migration policy |

## Дублирование и несколько источников истины

Наиболее значимое дублирование сгруппировано так:

1. **Ownership состояния:** pause, HUD, joystick и player control управляются
   разными call sites без tokens.
2. **Persistence identity:** явные ID сосуществуют с именем GameObject/parent.
3. **Worker cargo:** `CarriedAmount` и обычный `InventoryData`.
4. **Content availability:** blacklist, discovery, scene scans, build-site IDs и
   daily catalog.
5. **UI authoring:** prefab, runtime builder и editor rebuild для одного окна.
6. **Localization:** optional table, defaults, asset-local text и caller
   fallback.
7. **Time:** local time, UTC device time и GamePush server time.
8. **Legacy worker model:** `Silo/Farmer` и новый `FarmWorkerHouse`.

## Что безопасно рефакторить до релиза

Ниже не «обязательный новый sprint», а безопасная граница работ. Выполнять
только после уже запланированных release blockers.

1. **R01: reason-based pause arbiter** внутри `GamePushService`, не меняя его
   публичный API. Это единственный структурный change, который одновременно
   закрывает подтверждённый релизный риск.
2. **Read-only editor/build validators**:
   - пустые/duplicate persistent ID;
   - обязательные UI refs/layout markers;
   - ровно один output и отсутствие duplicate resource rows;
   - наличие authored kitchen/workshop/habitat components;
   - unreachable quest/recipe item ID.
3. **R06: устранить подтверждённое расхождение четырёх fish ID** после решения,
   когда именно они должны открываться. Это небольшое изменение данных/policy,
   но его нужно проверить в gameplay.
4. **Static event reset** для `QuestEvents`, localization/progression buses с
   повторным Editor play/reload test.
5. **Characterization tests без изменения поведения** для save conflict,
   worker mid-carry и duplicate resource costs. Они снижают риск следующих
   рефакторингов и не требуют менять production flow.

Допустимо отдельно вынести чистый `SaveConflictResolver`, только если сначала
зафиксировать текущее поведение тестами и не менять порядок сравнения.

## Что лучше отложить после релиза

1. Массовую миграцию всех окон на `ModalLease` за один diff.
2. Изменение save keys inventory/silo и удаление name-based aliases.
3. Выбор нового authoritative источника worker cargo без старых save fixtures.
4. Удаление runtime UI builders и auto-created scene triggers.
5. Полное разделение `GamePushService`.
6. Полное разделение `IslandManager`, изменение `OnSaveGame` и save schema.
7. Удаление legacy `GameData` fields, silo worker и старых prefab paths.
8. Перепись `PlayerController`, movement/input/animation stack.
9. Замена singleton на DI/service locator или добавление asmdef по всему
   gameplay-коду.
10. Полная миграция localization и economy/content данных в новые assets.
11. Смена daily/reset semantics на server time без migration tests.

## Топ-10 рефакторингов по отдаче

1. **Reason-based `PauseArbiter`.** Максимальная прямая отдача перед релизом:
   предотвращает ранний resume при пересекающихся SDK событиях.
2. **Единый content availability resolver.** Устраняет уже найденное
   противоречие и упрощает добавление recipes/orders/quests.
3. **Persistent ID validator и alias migration plan.** Дешёво предотвращает
   наиболее дорогой класс ошибок — потерю или orphaning прогресса.
4. **Атомарный `ResourceTransaction`.** Закрывает partial spend и создаёт один
   контракт для buildings, upgrades и production.
5. **Token-based modal ownership.** Убирает повторяющиеся fragile open/close
   sequences и конфликты HUD/control.
6. **Один источник worker cargo.** Устраняет lifecycle-зависимость и двойное
   сохранение одного значения.
7. **Prefab-only runtime UI + editor validators.** Удаляет тысячи строк
   дублирующего authoring-кода и делает проверенный prefab реальным source of
   truth.
8. **`SaveConflictResolver` и `SaveCoordinator` за facade `IslandManager`.**
   Делает критичную persistence policy тестируемой без изменения JSON.
9. **Внутренняя декомпозиция `GamePushService` при сохранении facade.**
   Изолирует ads/payments/cloud callbacks и снижает риск следующих SDK changes.
10. **Единый `GameClock`.** Устраняет расхождение local/UTC/server day boundary
    и упрощает все daily/offline системы.

## Рекомендуемый порядок

### До релиза

1. Реализовать и проверить R01.
2. Добавить validators из R03/R05/R07/R08.
3. Принять решение и исправить R06.
4. Не начинать большие split/migration, пока не завершены hosted GamePush и
   production WebGL проверки из release audit.

### Сразу после релиза

1. Ввести modal ownership R02.
2. Зафиксировать old-save fixtures и решить R04/R03 migration.
3. Ввести atomic resource transaction R05.
4. Сделать prefab единственным runtime UI source и убрать auto-healing R07/R08.

### Затем

1. Декомпозировать save/cloud R10.
2. Декомпозировать GamePush facade internals R09.
3. Ввести общий content metadata/clock слой R06/R13.
4. Только после этого разделять player/resource state и чистить legacy R11/R15.

## Что не следует делать

- Не менять существующие serialized/save IDs «на более красивые» без aliases.
- Не удалять legacy JSON fields только потому, что они больше не записываются
  основным flow.
- Не заменять все singleton одним новым глобальным service locator.
- Не создавать единый `EconomyManager`, копирующий значения Item/Recipe/Config
  assets.
- Не вводить глубокую иерархию базовых UI-классов для устранения похожих
  helper-методов.
- Не включать asmdef/namespace/package restructuring в релизный bug-fix diff.
- Не удалять runtime fallback до editor validation и проверки release prefab.
- Не совмещать рефакторинг pause, cloud, payments и save schema в одну задачу.

## Итог

Текущая архитектура достаточно стабильна для релиза при условии закрытия
reason-based pause и уже известных release checks. Самые опасные места — не
«длинные файлы» как таковые, а отсутствие явного владельца состояния,
неоднозначная identity сохранений и скрытые runtime-fallback.

Оптимальная стратегия: до релиза добавить ownership только там, где уже есть
подтверждённый lifecycle-риск, поставить validators на границах данных и не
трогать save/UI/SDK фасады массово. После релиза — постепенно оставлять
существующие фасады на месте, вынося из них чистые policy/state-компоненты с
характеризационными тестами.
