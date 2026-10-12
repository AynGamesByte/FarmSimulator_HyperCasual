mergeInto(LibraryManager.library, {
  $FarmingIslandSaveSyncState: {
    syncing: false,
    pending: false,

    flush: function () {
      FarmingIslandSaveSyncState.syncing = true;
      FarmingIslandSaveSyncState.pending = false;

      FS.syncfs(false, function (error) {
        FarmingIslandSaveSyncState.syncing = false;

        if (error) {
          console.error('[SaveSystem] Failed to sync persistent files to IndexedDB.', error);
        }

        if (FarmingIslandSaveSyncState.pending) {
          FarmingIslandSaveSyncState.flush();
        }
      });
    }
  },

  FarmingIsland_SyncPersistentFileSystem__deps: ['$FarmingIslandSaveSyncState'],
  FarmingIsland_SyncPersistentFileSystem: function () {
    if (typeof FS === 'undefined' || typeof FS.syncfs !== 'function') {
      return;
    }

    if (FarmingIslandSaveSyncState.syncing) {
      FarmingIslandSaveSyncState.pending = true;
      return;
    }

    FarmingIslandSaveSyncState.flush();
  }
});
