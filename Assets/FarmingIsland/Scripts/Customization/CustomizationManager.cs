using UnityEngine;
using System.Collections.Generic;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationManager : MonoBehaviour
    {
        public static CustomizationManager Instance { get; private set; }

        [SerializeField] private CustomizationDatabase database;
        [SerializeField] private CustomizationWindow windowPrefab;

        private CustomizationWindow activeWindow;
        private List<string> ownedItems = new List<string>();

        public CustomizationDatabase Database => database;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void OpenWindow()
        {
            if (activeWindow == null)
            {
                activeWindow = Instantiate(windowPrefab, UIManager.Instance.transform);
                activeWindow.Initialize(this);
            }
            activeWindow.gameObject.SetActive(true);
            UIManager.Instance.ToggleHUD(false);
        }

        public void CloseWindow()
        {
            if (activeWindow != null)
            {
                activeWindow.gameObject.SetActive(false);
                UIManager.Instance.ToggleHUD(true);
            }
        }

        public bool IsOwned(string id)
        {
            return ownedItems.Contains(id);
        }

        public bool TryPurchase(CustomizationItem item)
        {
            if (IsOwned(item.id)) return true;

            if (IslandManager.Instance.Coin >= item.price)
            {
                IslandManager.Instance.Coin -= item.price;
                ownedItems.Add(item.id);
                // In a real game, we would save this to GameData
                return true;
            }

            return false;
        }

        public void Equip(CustomizationItem item)
        {
            Debug.Log($"Equipping {item.name} from category {item.category}");
            // Here you would find the character and swap the prefab part
        }
    }
}