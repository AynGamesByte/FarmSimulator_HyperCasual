from pathlib import Path
p=Path('.agent/SAVE_REFACTOR.md')
s=p.read_text(encoding='utf-8-sig')
s=s.replace('таймер 30 секунд','таймер 15 секунд')
s=s.replace('первого 30-секундного тика','первого 15-секундного тика')
s=s.replace('**30 секунд**','**15 секунд**')
s=s.replace('**два периодических Sync в минуту**','**четыре периодических Sync в минуту**')
s=s.replace('обычного 30-секундного автосейва','обычного 15-секундного автосейва')
s=s.replace('посадка/полив через игровые события, обычные продажи, изменение кошелька','посадка/полив через игровые события, изменение кошелька')
s=s.replace('| Завершение строительства | `BuildingManager` |','| Завершение строительства, включая улей, рыбную и крабовую ловушки | `BuildingManager.TryBuild` → SaveNow, причина `construction: <SiteId>` |\n| Каждая успешная продажа торговцу | `MerchantWindow.HandleSell` → SaveNow, причина `merchant sale` |')
anchor='### Фокус, пауза и выход'
assert s.count(anchor)==1
s=s.replace(anchor,'''После успешной продажи запрос ставится после удаления проданных предметов и начисления денег. Пустая или неуспешная продажа не создаёт важного сейва. Автопродажи работников не переводились на немедленную отправку этим изменением.

Для `apiary_01`, `fish_trap_01`, `crab_trap_01` проверены реальные BuildingData и путь `BuildingManager.TryBuild`. Стоимости включают BeeKit, FishingNet и CrabCage соответственно. Все эти постройки уже использовали важный сейв; теперь причина в диагностике содержит конкретный SiteId. Списание ресурсов, BuiltSiteIds и восстановимый инвентарь/ресурсный кошелёк собираются в один полный JSON. Отдельного Sync списания до сохранения готовой постройки нет.

Важный запрос использует существующее окно 0,2 секунды и последовательную очередь. Он не ждёт периодического тика; активный Sync, платёжная блокировка и пауза после сетевой ошибки могут задержать отправку. Ошибка оставляет изменения dirty для повтора. Журнал IAP, подтверждение доставки до Consume и восстановление покупок этим изменением не упрощались.

Асинхронный Sync не гарантирует сохранение последнего действия при мгновенном закрытии вкладки до ответа сервера. Согласованный снимок предотвращает отдельное сохранение расхода предмета без постройки; защита платёжной выдачи по-прежнему требует успешного подтверждения снимка до Consume. Абсолютная гарантия при любых сбоях, конфликтах профиля или неоднозначных чеках не заявляется.

'''+anchor)
s=s.replace('Большинство важных событий сейчас используют общую причину `important action`;','Продажи используют причину `merchant sale`, постройки — `construction: <SiteId>`. Большинство остальных важных событий используют общую причину `important action`;')
validation='''При переходе на 15 секунд и важных сейвах продаж/строительства Unity скомпилировала изменённые скрипты. Пройдено **35 изолированных утверждений Edit Mode** (включая подготовку ресурсов): реальный Player Inventory и кошелёк, TryBuild с настоящими Apiary/FishTrap/CrabTrap assets, остатки платных предметов и BuiltSiteIds в одном JSON, запрос после продажи с реальным MerchantWindow prefab, сохранение денег и удалённых товаров в одном снимке, отказ подтверждения и новые изменения во время старого Sync. Ответы Sync подставлялись вручную; реальные сеть, платёж и серверная запись не использовались. Доказательства — `tmp/ImportantSaveValidationTask.cs`, `tmp/important-save-validation.txt`. Временный Editor asset удалён. В браузере эти изменения ещё не проверены.

'''
anchor='## 10. Что удалено и что оставлено'
assert s.count(anchor)==1
s=s.replace(anchor,validation+anchor)
p.write_text(s,encoding='utf-8')
p=Path('.agent/STATE.md')
s=p.read_text(encoding='utf-8-sig')
start=s.index('# Relevant Files')
s='# Goal\n15-second dirty autosave and important merchant-sale saves completed. Apiary/fish/crab construction uses existing important save, now logged by SiteId; paid costs and built state verified in one JSON. User browser verification remains.\n\n'+s[start:]
s=s.replace('# Relevant Files\n','# Relevant Files\nData/SaveManager.cs; UI/Merchant/MerchantWindow.cs; Buildings/BuildingManager.cs, BuildSite.cs and BuildingCost.cs; Inventories/Inventory.cs (inspected); actual Resources/Buildings/Apiary,FishTrap,CrabTrap assets and Level01 site IDs (inspected). Evidence tmp/ImportantSaveValidationTask.cs and important-save-validation.txt.\n')
s=s.replace('One Unity dirty-only30s timer;','One Unity dirty-only15s timer;')
s=s.replace('# Completed\n','# Completed\nAutosave interval15s (about4 periodic Sync/min while continuously dirty); merchant successful sale now requests SaveNow after stock removal/coin grant with merchant sale reason. All construction retains SaveNow after costs and built state; reason construction:SiteId makes apiary/fish/crab observable. Real IAP items and scene sites verified. Native Unity compilation and35 isolated assertions passed (includes fixtures), actual inventory/build methods/merchant prefab and JSON restoration, manual Sync acknowledgements only. Paid spending and built flags, or sale goods and money, share one snapshot. Failed save stays dirty; prior Sync cannot acknowledge later sale. Payment journals/Consume protections unchanged. Temporary Editor helper removed, evidence in tmp.\n')
s=s.replace('# Next\n','# Next\nUser browser check of15s dirty-only autosave, important merchant sale, apiary/fish/crab save/reload and offline/retry. Immediate requests batch0.2s; cannot promise cloud completion on instant tab close.\n')
p.write_text(s,encoding='utf-8')
print('Report and compact state updated.')
