import sys
sys.path.insert(0,'tmp')
from save_refactor_tools import read,write,edit
ru='Покупка ожидает восстановления. Если после перезапуска товар не появился, обратитесь в поддержку.'
en='The purchase is awaiting recovery. If restarting does not restore the goods, contact support.'
p='Assets/FarmingIsland/Scripts/Localization/LocalizationDefaults.cs';s=read(p)
lines=s.splitlines(True);idx=next(i for i,line in enumerate(lines) if 'new Entry("ui.toast.purchase_pending"' in line)
lines[idx]='            new Entry("ui.toast.purchase_pending", "'+ru.encode('unicode_escape').decode('ascii')+'", "'+en+'"),\n'
write(p,''.join(lines))
edit('Assets/FarmingIsland/Scripts/UI/Merchant/SpecialGoodsShopWindow.cs',[( 'Покупка не потеряна и будет восстановлена автоматически',ru)])
edit('.agent/SAVE_REFACTOR.md',[(
'''Чек и журнал сохраняются для разбора: смена строкового payload/даты сама по себе не доказывает новый платёж.''',
'''Чек и журнал сохраняются для разбора: смена строкового payload/даты сама по себе не доказывает новый платёж. Сообщение об ожидающей покупке больше не обещает обязательное автоматическое восстановление; если перезапуск не помог, оно предлагает обратиться в поддержку.''')])
p='.agent/STATE.md';s=read(p).replace('SpecialGoodsPurchaseRecovery.cs; Resources','SpecialGoodsPurchaseRecovery.cs; UI/Merchant/SpecialGoodsShopWindow.cs; Localization/LocalizationDefaults.cs; Resources')
s=s.replace('Current: Unity Editor recompilation and26','Pending-purchase toast no longer promises guaranteed automatic restoration; support advised if restart does not restore goods.\nCurrent: Unity Editor recompilation and26')
write(p,s)
print('Pending-purchase wording now states recovery is pending and offers support for unresolved cases.')
