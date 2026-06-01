using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class ActiveBoostersPanel : MonoBehaviour
    {
        [SerializeField] private BoosterManager boosterManager;
        [SerializeField] private BoosterSlotUI[] boosterSlots;

        private void Start()
        {
            if (boosterManager == null)
                boosterManager = FindFirstObjectByType<BoosterManager>();

            if (boosterManager != null)
                boosterManager.OnBoostersChanged += Refresh;

            Refresh();
        }

        private void OnDestroy()
        {
            if (boosterManager != null)
                boosterManager.OnBoostersChanged -= Refresh;
        }

        private void Refresh()
        {
            if (boosterSlots == null) return;

            int activeCount = boosterManager != null ? boosterManager.ActiveBoosters.Count : 0;

            for (int i = 0; i < boosterSlots.Length; i++)
            {
                BoosterSlotUI slot = boosterSlots[i];
                if (slot == null) continue;

                if (i < activeCount)
                    slot.Show(boosterManager.ActiveBoosters[i]);
                else
                    slot.gameObject.SetActive(false);
            }
        }
    }
}
