using UnityEngine;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland
{
    internal static class PerkUiBootstrap
    {
        private const string WindowResourcePath = "UI/PerkWindow";
        private static bool registered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Register()
        {
            if (!registered)
            {
                registered = true;
                SceneManager.sceneLoaded += HandleSceneLoaded;
            }

            EnsureUi();
        }

        private static void HandleSceneLoaded(
            Scene scene,
            LoadSceneMode mode)
        {
            EnsureUi();
        }

        private static void EnsureUi()
        {
            UIManager uiManager = UIManager.Instance != null
                ? UIManager.Instance
                : Object.FindFirstObjectByType<UIManager>();
            if (uiManager == null)
                return;

            Canvas canvas = uiManager.GetComponentInChildren<Canvas>(true);
            if (canvas == null)
                return;

            PerkWindow window = uiManager.GetComponentInChildren<PerkWindow>(true);
            if (window == null)
            {
                PerkWindow prefab = Resources.Load<PerkWindow>(
                    WindowResourcePath);
                if (prefab != null)
                {
                    window = Object.Instantiate(
                        prefab,
                        LandscapeCanvasAdapter.ResolveContentRoot(canvas));
                    window.name = prefab.name;
                    window.Hide();
                }
            }

            // Perks are opened by clicking the existing experience HUD. Keep
            // legacy scene instances hidden, but preserve their prefab asset.
            PerkWindowOpenButton legacyButton =
                uiManager.GetComponentInChildren<PerkWindowOpenButton>(true);
            if (legacyButton != null)
                legacyButton.gameObject.SetActive(false);
        }
    }
}
