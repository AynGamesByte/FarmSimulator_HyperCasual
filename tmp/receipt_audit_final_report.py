import sys
sys.path.insert(0,'tmp')
from save_refactor_tools import read,write
p='.agent/SAVE_REFACTOR.md';s=read(p).replace('Установленный `GP_Payments.FetchPlayerPurchases`','Установленный класс `GamePush.FetchPlayerPurchases`')
old='''До отмены проверок Unity Editor скомпилировала основные изменения; выполнены 28 изолированных утверждений Edit Mode и проверки запуска/сбора/настроек/объединения запросов в реальном Editor Play Mode. Реальные сеть и покупки не использовались. Финальные изменения после остановки не тестировались повторно; WebGL/IL2CPP сборки и браузерного выполнения новой версии не было.'''
new='''До отмены общих проверок Unity Editor скомпилировала основные изменения; выполнены 28 изолированных утверждений Edit Mode и проверки запуска/сбора/настроек/объединения запросов в реальном Editor Play Mode. После остановки общая проверка игрового поведения не возобновлялась.

При отдельном аудите повторяемых покупок изменённые скрипты вновь скомпилированы Unity Editor. Пройдено **26 изолированных проверок Edit Mode**: одинаковые поля разных чеков действительно дают одинаковый ключ; отсутствие раннего Consume; отказ Sync доставки; повтор без двойной выдачи; блокировка во время очистки; сбой очистки после успешного платежа; отсутствие нового checkout при отказе Sync границы; восстановление JSON-снимка после Consume; повторная выдача после границы; восстановление сохранённой выдачи до Consume; неоднозначные/несколько чеков; смена профиля. Доказательство совпадающего ключа не подменяется тестом двух разных дат, как в прежней проверке.

Это выполнение реального клиентского кода с ручным подтверждением снимков SaveManager и платёжным эмулятором установленного SDK. SDK-эмулятор не создаёт настоящий новый чек на Purchase, поэтому новый checkout проверен через его штатный Editor callback, а совпадающий ключ и выдача после очистки проверены отдельно на двух объектах `FetchPlayerPurchases`. Сбои серверного Consume/Fetch и потеря реальных ответов изучены по веткам кода; настоящая сеть не отключалась и реальные платежи не проводились. Временный проверочный asset и его .meta убраны; исходник и результаты оставлены в `tmp/ReceiptAuditValidationTask.cs` и `tmp/receipt-audit-validation.txt`.

WebGL/IL2CPP сборки и браузерного выполнения новой версии не было. В браузере особенно нужны два платежа подряд одного SKU, перезагрузка после выдачи и после Consume, отключение сети на Sync и сверка с историей оплаты GamePush. Эти проверки пользователь выполняет самостоятельно.'''
assert old in s
write(p,s.replace(old,new))
write('.agent/STATE.md','''# Goal
Completed targeted audit and fix of repeatable GamePush purchases after the saves refactor. User will perform real browser/game verification; no broad QA resumed.

# Relevant Files
.agent/SAVE_REFACTOR.md; Data/SaveManager.cs and GameData.cs; Island/IslandManager.cs; Integrations/GamePush/GamePushService.cs and SpecialGoodsPurchaseRecovery.cs; Resources/Data/SpecialGoodsCatalog.asset.
Evidence: tmp/ReceiptAuditValidationTask.cs, tmp/receipt-audit-validation.txt; prior save results in tmp/save-refactor-validation.txt and tmp/save-refactor-play.txt.

# Established Facts
SDK ready follows player.ready. Saves use installed Set/SetScore/Sync(preferred,false)/DisableAutoSync/events. User confirmed preferred points to GamePush Cloud. No normal Load, custom WebGL files/IndexedDB/PlayerPrefs, merge or forceOverride.
GameData v8 retains gameplay collectors and v7 compatibility; settings added. New JSON10178B/gzip1789; migrated Editor13235B/gzip2439. No real cloud or maximum world sample.
Installed GamePush.FetchPlayerPurchases has tag/productId/payload/createdAt/expiredAt/gift/subscribed, no transaction ID. Purchase/Consume callbacks return product ID/tag. SHA256 ReceiptKey is only a fingerprint: distinct receipts with identical fields collide. createdAt uniqueness is undocumented, payload is platform-dependent.
Current SpecialGoods catalog: repeatable resource IAP SPECIAL_RESOURCES_950; resources_100/400 are diamonds-only. Other repeatable paid items: SPECIAL_BEE_KIT/FISHING_NET/CRAB_CAGE. Panel untouched.

# Decisions
One Unity dirty-only30s timer; important saves batch0.2s; failure cooldown5s. Version-bound callbacks, profile generation drains old Sync. SDK conflict-selected progress rebuilds gameplay; OnConnect blocks older session.
New repeatable checkout requires fresh Fetch with no old receipt, then acknowledged empty-journal snapshot. Existing receipt resumes without new payment. Grant+RewardGranted snapshot must be acknowledged before Consume. Hold purchase lock through cleanup result; next checkout always reconfirms clean boundary. Paid result remains success after grant saved+Consume even if cleanup Sync fails.
New checkout usually3 own full Syncs: boundary/delivery/cleanup. Recovery usually2. Only boundary/delivery/cleanup phases allow full Sync during purchase lock. Our Fetch calls serialized, background Fetch blocked during checkout/Consume.
Keep ReceiptKey format compatible, never claim unique payment ID. Multiple same-product receipts or changed/legacy empty fingerprints against granted journals block automatic grant/Consume. Equal fingerprint with stale journal from another client cannot be disambiguated; no absolute exactly-once guarantee. Stronger guarantee needs documented per-payment ID/token plus atomic server accounting.
No commits, pushes, branches, SDK edits, panel edits or subagents.

# Completed
Original save subsystem simplification complete. Detailed Russian SAVE_REFACTOR report updated with payment fields, bounded guarantees, interruption table, safe alternatives and actual catalog.
Prior: Editor main compilation,28 isolated assertions and limited PlayMode startup/collection/settings/batching; broader tests cancelled at user request.
Current: Unity Editor recompilation and26 targeted isolated payment assertions passed. Uses real client code, SDK Editor emulator and manual snapshot acknowledgement; no real money/network. Temporary test asset/meta removed, source/evidence retained in tmp.

# Next
User browser checks: two same-SKU payments, interrupted delivery/Sync/Consume/cleanup, real offline errors and receipt history; general gameplay/cloud/profile/tab/device behavior.

# Issues
No WebGL/IL2CPP compilation or real browser/network/IAP/device/tab verification. Editor emulator does not create receipts on Purchase; same-field receipts and post-boundary grant checked separately. Real Consume/Fetch error paths inspected, not exercised against a server.
Remaining general-gameplay refinements not broadly retested. Full-world growth is an estimate. Mining lag connection to saves not profiled.
''')
print('Report and compact state updated; 26 isolated checks recorded with limitations.')
