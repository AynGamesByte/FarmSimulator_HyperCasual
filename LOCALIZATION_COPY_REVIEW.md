# Локализация: тексты для сокращения

Это редакторский список. Формулировки оставлены без изменений, чтобы можно было вручную согласовать русский и английский варианты. После правки проверьте переносы на телефоне, особенно в кнопках и подсказках.

Все ключи в таблице находятся в [LocalizationDefaults.cs](Assets/FarmingIsland/Scripts/Localization/LocalizationDefaults.cs). У каждой записи порядок полей: ключ, русский, английский. Сохраняйте плейсхолдеры {0}, {1} и теги TextMeshPro.

| Место / ключ | Сейчас RU | Сейчас EN | Почему проверить |
| --- | --- | --- | --- |
| Покупка автопродажи — ui.auto_sell_purchase.description | Автоматически продаёт урожай, когда склад домика заполнен. | Automatically sells crops when a farmer house storage is full. | Длинное пояснение в небольшом окне. |
| Покупка автопродажи — ui.auto_sell_purchase.permanent | РАЗБЛОКИРУЕТСЯ НАВСЕГДА ДЛЯ ВСЕХ ДОМИКОВ | PERMANENT UNLOCK FOR ALL FARMER HOUSES | Длинная строка капсом. |
| Домик рабочего — ui.worker_house.worker_description | Наймите рабочего, и он будет сам сажать, поливать и собирать урожай. | Hire a worker to plant, water, and harvest this field. | Много действий в одной подсказке. |
| Домик рабочего — ui.worker_house.worker_upgrade_description | Работает быстрее, собирает больше и охватывает большую площадь. | Works faster, gathers more, and covers a larger area. | Длинная подсказка об улучшении. |
| Домик рабочего — ui.worker_house.hire_hint | После найма рабочий начнёт обслуживать это поле. | The worker will start tending this field after being hired. | Повторяет смысл кнопки найма. |
| Домик рабочего — ui.worker_house.next_upgrade_format | Следующее улучшение:<br>{0}: {1} → &lt;color=#45DE63&gt;{2}&lt;/color&gt; | Next upgrade:<br>{0}: {1} → &lt;color=#45DE63&gt;{2}&lt;/color&gt; | Заголовок и значение занимают две строки; сохранить форматирование. |
| Доска заказов — ui.order_board.no_orders | Заказы появятся после открытия первого ресурса | Orders will appear after discovering your first resource | Длинное сообщение в пустом списке. |
| Окно животных — ui.animal_habitat.upgrade_building_hint_format | Улучшите здание до уровня {0}, чтобы открыть животное. | Upgrade the building to level {0} to unlock this animal. | Длинная подсказка о блокировке. |
| Окно животных — ui.animal_habitat.purchase_hint | После покупки животное появится рядом со зданием. | The animal will appear near the building after purchase. | Подсказку можно сделать короче. |
| Окно животных — ui.animal_habitat.upgrade_hint | Улучшение сокращает время производства ресурса. | Upgrades reduce product creation time. | Длинное описание эффекта. |
| Верстак — ui.workbench.next_description | Следующий уровень улучшит выделенные характеристики. | The next level improves the highlighted stats. | Длинная подпись у характеристик. |
| Рыбалка — ui.fishing.passive_hint | После поклёвки рыба ловится сама. | After a bite, the catch progresses automatically. | Английская подсказка заметно длиннее русской. |
| Рыбалка — ui.fishing.timing_hint | Подсекай, когда бегунок в зелёной зоне | Hook when the cursor is in a green zone | Подсказка над управлением. |
| Дерево — ui.fruit_tree.shake_hint_desktop | Удерживай ЛКМ и двигай мышь влево-вправо! | Hold LMB and move the mouse left and right! | Длинная подсказка действия. |
| Особые товары — ui.special_shop.catalog_subtitle | Ресурсы, улучшения и особые инструменты | Resources, upgrades and special tools | Подзаголовок каталога. |
| Особые товары — ui.special_shop.subtitle | Покупки сразу попадают в инвентарь | Purchases go straight to your inventory | Пояснение под заголовком. |
| Особые товары — ui.special_shop.choice_hint | Выберите оплату алмазами или реальными деньгами | Pay with diamonds or real money | Подсказка в узкой области оплаты. |
| Ежедневные задания — ui.daily_quests.hint | Выполни задания и забери награды | Complete quests and claim rewards | Можно сократить подпись под заголовком. |
| Награды — ui.reward_choice.description | Выберите, как забрать награду | Choose how to collect your reward | Избыточно рядом с двумя кнопками получения. |
| Уведомление — ui.toast.purchase_pending | Покупка не потеряна и будет восстановлена автоматически | The purchase is safe and will be restored automatically | Длинное временное сообщение. |
| Кнопка взаимодействия — ui.interaction.use | Взаимодействовать | Interact | Русский вариант занимает много места на кнопке. |
| Кнопка кухни — ui.kitchen.not_enough | НЕ ХВАТАЕТ ИНГРЕДИЕНТОВ | NOT ENOUGH INGREDIENTS | Длинный текст состояния кнопки. |

## Где редактировать другие переводы

- Основные подписи UI, уведомления и форматные строки: [LocalizationDefaults.cs](Assets/FarmingIsland/Scripts/Localization/LocalizationDefaults.cs). Этот список работает без настройки в панели GamePush.
- В части старых записей русские буквы представлены последовательностями Unicode вида \u041F; при ручной правке их можно заменить обычной кириллицей в UTF-8 файле.
- Имена и описания контента в ассетах: поля LocalizedString (russian и english) в соответствующем ScriptableObject через Inspector. Определение полей находится в [LocalizedString.cs](Assets/FarmingIsland/Scripts/Localization/LocalizedString.cs). Если у записи заполнен key, текст берётся по ключу из общих переводов; локальные поля служат запасным вариантом.
- Часть подписей пока хранится прямо в парных строках скриптов: [PerkWindow.cs](Assets/FarmingIsland/Scripts/UI/Perks/PerkWindow.cs), [PerkUiFormatting.cs](Assets/FarmingIsland/Scripts/UI/Perks/PerkUiFormatting.cs), [CustomizationDatabase.cs](Assets/FarmingIsland/Scripts/Customization/CustomizationDatabase.cs), [DailyQuestDefinition.cs](Assets/FarmingIsland/Scripts/DailyQuests/DailyQuestDefinition.cs) и [RewardHubWindow.cs](Assets/FarmingIsland/Scripts/UI/Rewards/RewardHubWindow.cs). Эти фразы редактируются в соответствующих файлах, а не в общей таблице.
- Необязательная [LocalizationTable.cs](Assets/FarmingIsland/Scripts/Localization/LocalizationTable.cs) позволяет переопределять ключи через asset, но сейчас в сцене таблица не назначена (table = None). Поэтому обычные правки делайте в LocalizationDefaults.cs и ассетах контента.
- Язык интерфейса выбирает [LocalizationManager.cs](Assets/FarmingIsland/Scripts/Localization/LocalizationManager.cs): при готовности GamePush читает GP_Language.Current(), русский включает только для Language.Russian, остальные языки отображает на английском. Изменение языка SDK обрабатывается через GP_Language.OnChangeLanguage.

Для этих игровых текстов в панели GamePush отдельную таблицу переводов создавать не требуется: GamePush сообщает язык игрока, а сами RU/EN строки хранятся в проекте. Тексты интерфейса самого GamePush, если они используются, настраиваются отдельно на стороне платформы.

Сокращения и финальные варианты RU/EN в код не вносились.
