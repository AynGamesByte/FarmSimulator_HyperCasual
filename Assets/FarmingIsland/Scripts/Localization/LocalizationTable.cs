using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [CreateAssetMenu(fileName = "LocalizationTable", menuName = "Farming Island/Localization Table")]
    public class LocalizationTable : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string key;
            [TextArea] public string russian;
            [TextArea] public string english;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        private Dictionary<string, int> indexByKey;

        public bool TryGet(string key, GameLanguage language, out string value)
        {
            value = null;

            if (string.IsNullOrWhiteSpace(key))
                return false;

            EnsureIndex();
            if (indexByKey == null || !indexByKey.TryGetValue(key, out int index))
                return false;

            Entry entry = entries[index];
            string localized = language == GameLanguage.Russian ? entry.russian : entry.english;
            if (string.IsNullOrEmpty(localized))
                return false;

            value = localized;
            return true;
        }

        private void EnsureIndex()
        {
            if (indexByKey != null)
                return;

            indexByKey = new Dictionary<string, int>(StringComparer.Ordinal);
            if (entries == null)
                return;

            for (int i = 0; i < entries.Length; i++)
            {
                string key = entries[i].key;
                if (string.IsNullOrWhiteSpace(key) || indexByKey.ContainsKey(key))
                    continue;

                indexByKey.Add(key, i);
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            indexByKey = null;
        }
#endif
    }
}
