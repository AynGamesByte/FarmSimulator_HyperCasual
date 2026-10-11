from pathlib import Path
import hashlib,json
root=Path.cwd()
oldhash=json.loads((root/'tmp/trap-window-task-before-hashes.json').read_text())
outputs={}
def edit(path,replacements):
    p=root/path; before=p.read_bytes()
    assert hashlib.sha256(before).hexdigest()==oldhash[path],path
    text=before.decode('utf-8-sig').replace('\r\n','\n')
    for replacement in replacements:
        old,new,*counts=replacement; count=counts[0] if counts else 1
        assert text.count(old)==count,(path,old[:85],text.count(old))
        text=text.replace(old,new,count)
    data=text.replace('\n','\r\n' if b'\r\n' in before else '\n').encode()
    outputs[p]=(b'\xef\xbb\xbf' if before.startswith(b'\xef\xbb\xbf') else b'')+data

edit('Assets/FarmingIsland/Scripts/Island/Props/PassiveResourceProducer.cs',[
('        private bool initialized;','''        private bool initialized;
        private TrapWindow activeWindow;
        private BuildSite buildSite;

        public ItemData ResourceItem => resourceItem;
        public int SlotCapacity => Mathf.Max(1, maxStoredCollections);
        public int StoredCount => GetAvailableCollections();
        public string DisplayName => buildSite != null && buildSite.BuildingData != null
            ? buildSite.BuildingData.DisplayName
            : resourceItem != null ? resourceItem.DisplayName : gameObject.name;'''),
('''        private void Awake()
        {
            Collider''','''        private void Awake()
        {
            buildSite = GetComponentInParent<BuildSite>();
            Collider'''),
('''            CancelInvoke(nameof(RefreshInteraction));
            PlayerInteraction.Unregister(this);
            currentPlayer = null;''','''            CancelInvoke(nameof(RefreshInteraction));
            PlayerInteraction.Unregister(this);
            CloseWindow();
            currentPlayer = null;''',2),
('''            if (currentPlayer == null || resourceItem == null || GetAvailableCollections() <= 0)''','''            if (currentPlayer == null || resourceItem == null)'''),
('''            PlayerInteraction.Register(
                this,
                currentPlayer,''','''            if (activeWindow != null && activeWindow.gameObject.activeSelf)
                return;

            PlayerInteraction.Register(
                this,
                currentPlayer,'''),
('''                Collect);
        }

        private void Collect()''','''                OpenWindow);
        }

        private void OpenWindow()
        {
            if (currentPlayer == null || resourceItem == null)
            {
                PlayerInteraction.Resume(this);
                return;
            }

            TrapWindow window = UIManager.Instance != null
                ? UIManager.Instance.GetComponentInChildren<TrapWindow>(true)
                : null;
            if (window == null)
                window = FindFirstObjectByType<TrapWindow>(FindObjectsInactive.Include);
            if (window == null)
            {
                var prefab = Resources.Load<TrapWindow>("UI/TrapWindow");
                if (prefab != null)
                    window = Instantiate(prefab, UIManager.Instance != null ? UIManager.Instance.UiRoot : null);
            }
            if (window == null)
            {
                PlayerInteraction.Resume(this);
                return;
            }

            activeWindow = window;
            currentPlayer.IsControllable = false;
            UIManager.Instance?.ReleaseJoystick();
            window.transform.SetAsLastSibling();
            window.Show(this, currentPlayer);
        }

        public void CloseWindow()
        {
            if (activeWindow == null)
                return;

            bool wasOpen = activeWindow.gameObject.activeSelf;
            activeWindow.Hide();
            activeWindow = null;
            if (wasOpen && currentPlayer != null)
                currentPlayer.IsControllable = true;
            PlayerInteraction.Resume(this);
        }

        public int TryCollectCollections(int requestedCollections)'''),
('''            if (currentPlayer == null || resourceItem == null)
                return;

            long collectionUtcTicks''','''            if (currentPlayer == null || resourceItem == null || requestedCollections <= 0)
                return 0;

            long collectionUtcTicks'''),
('''            int amount = collections * amountPerCycle;''','''            int amount = Mathf.Min(collections, requestedCollections) * amountPerCycle;'''),
('''            if (amount <= 0)
            {
                PlayerInteraction.Resume(this);
                return;
            }''','''            if (amount <= 0)
                return 0;'''),
('''                UIManager.Instance?.ShowInventoryFullMessage();
                PlayerInteraction.Resume(this);
                return;''','''                UIManager.Instance?.ShowInventoryFullMessage();
                return 0;'''),
('''            if (!inventory.AddItem(resourceItem.ItemId, collectedAmount))
            {
                PlayerInteraction.Resume(this);
                return;
            }''','''            if (!inventory.AddItem(resourceItem.ItemId, collectedAmount))
                return 0;'''),
('''            if (collectedCycles < collections)
                PlayerInteraction.Resume(this);
            else
                PlayerInteraction.Unregister(this);''','''            return collectedAmount;''')])

edit('Assets/FarmingIsland/Scripts/UI/Traps/TrapWindow.cs',[
('        private TMP_Text timerText;\n',''),
('        private TrapBuilding trap;','        private TrapBuilding trap;\n        private PassiveResourceProducer producer;'),
('''            if (trap == null)
                Hide();''','''            if (trap == null && producer == null)
                Hide();'''),
('''            if (trap == null)
                return;

            refreshTimer''','''            if (trap == null && producer == null)
                return;

            refreshTimer'''),
('''            trap = targetTrap;
            player = targetPlayer;''','''            trap = targetTrap;
            producer = null;
            ShowForPlayer(targetPlayer);
        }

        public void Show(
            PassiveResourceProducer targetProducer,
            PlayerController targetPlayer)
        {
            trap = null;
            producer = targetProducer;
            ShowForPlayer(targetPlayer);
        }

        private void ShowForPlayer(PlayerController targetPlayer)
        {
            player = targetPlayer;'''),
('''            if (trap == null)
                return;

            if (titleText''','''            if (trap == null && producer == null)
                return;

            if (titleText'''),
('''                titleText.text = trap.Config != null''','''                titleText.text = producer != null
                    ? producer.DisplayName.ToUpperInvariant()
                    : trap.Config != null'''),
('''            int capacity = trap.SlotCapacity;
            int visibleCapacity''','''            int capacity = producer != null ? producer.SlotCapacity : trap.SlotCapacity;
            int storedCount = producer != null ? producer.StoredCount : trap.StoredCount;
            int visibleCapacity'''),
('''                ItemData item = trap.GetSlotItem(i);
                bool filled = item != null;
                bool rare = filled && trap.IsSlotRare(i);''','''                ItemData item = producer != null
                    ? (i < storedCount ? producer.ResourceItem : null)
                    : trap.GetSlotItem(i);
                bool filled = item != null;
                bool rare = filled && trap != null && trap.IsSlotRare(i);'''),
('''                storedCountText.text = $"{trap.StoredCount} / {capacity}";

            if (timerText != null)
            {
                timerText.text = trap.IsFull
                    ? LocalizationManager.Tr(
                        "ui.trap.full",
                        "Trap is full")
                    : LocalizationManager.TrFormat(
                        "ui.trap.next_item_format",
                        FormatDuration(
                            trap.RemainingProductionSeconds));
            }

            bool canCollect = trap.StoredCount > 0;''','''                storedCountText.text = $"{storedCount} / {capacity}";

            bool canCollect = storedCount > 0;'''),
('''        private void RefreshUpgradeContent()
        {
            Inventory''','''        private void RefreshUpgradeContent()
        {
            if (trap == null)
                return;

            Inventory'''),
('''        private void CollectSlot(int slotIndex)
        {
            if (trap == null || player == null)''','''        private void CollectSlot(int slotIndex)
        {
            if ((trap == null && producer == null) || player == null)'''),
('''            if (!trap.TryCollectSlot(
                    slotIndex,''','''            if (producer != null)
            {
                if (slotIndex < 0 || slotIndex >= producer.StoredCount)
                    return;
                int amount = producer.TryCollectCollections(1);
                if (amount > 0)
                    FlyToInventory(producer.ResourceItem, source, amount);
                Refresh();
                return;
            }

            if (!trap.TryCollectSlot(
                    slotIndex,'''),
('''        private void CollectAll()
        {
            if (trap == null || player == null)
                return;

            var items''','''        private void CollectAll()
        {
            if ((trap == null && producer == null) || player == null)
                return;

            if (producer != null)
            {
                int amount = producer.TryCollectCollections(producer.StoredCount);
                if (amount > 0)
                    FlyToInventory(producer.ResourceItem,
                        slotViews.Count > 0 ? slotViews[0].Icon.rectTransform : null, amount);
                Refresh();
                return;
            }

            var items'''),
('''            ItemData item,
            RectTransform source)
        {
            GameFeelManager''','''            ItemData item,
            RectTransform source,
            int amount = 1)
        {
            GameFeelManager'''),
('''            gameFeel?.FlyItemToInventory(item, 1, source);''','''            gameFeel?.FlyItemToInventory(item, amount, source);'''),
('''            if (trap != null)
                trap.CloseWindow();
            else
                Hide();''','''            if (trap != null)
                trap.CloseWindow();
            else if (producer != null)
                producer.CloseWindow();
            else
                Hide();'''),
('''        private void ApplySelectedTab()
        {
            if (catchContent''','''        private void ApplySelectedTab()
        {
            if (producer != null)
                showingUpgrades = false;
            if (upgradesTabButton != null)
                upgradesTabButton.gameObject.SetActive(producer == null);

            if (catchContent'''),
('''                catchTabText.text = LocalizationManager.Tr(
                    "ui.trap.catch_tab",
                    "CATCH");''','''                catchTabText.text = producer != null
                    ? LocalizationManager.Tr("ui.button.claim", "CLAIM")
                    : LocalizationManager.Tr("ui.trap.catch_tab", "CATCH");'''),
('''            timerText = CreateText(
                "Timer",
                parent,
                string.Empty,
                16f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, -205f),
                new Vector2(560f, 30f));
            timerText.color = MutedTextColor;

''',''),
('''                timerText = FindComponent<TMP_Text>(
                    catchRoot,
                    "Timer");''','''                Transform legacyTimer = catchRoot.Find("Timer");
                if (legacyTimer != null)
                    legacyTimer.gameObject.SetActive(false);''')])
for path,data in outputs.items(): path.write_bytes(data)
print('Updated two scripts; existing production/save data logic preserved.')
