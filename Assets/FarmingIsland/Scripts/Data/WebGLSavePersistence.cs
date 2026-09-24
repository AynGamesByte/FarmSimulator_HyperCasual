using System.Runtime.InteropServices;

namespace CryingSnow.FarmingIsland
{
    internal static class WebGLSavePersistence
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void FarmingIsland_SyncPersistentFileSystem();
#endif

        public static void RequestSync()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            FarmingIsland_SyncPersistentFileSystem();
#endif
        }
    }
}
