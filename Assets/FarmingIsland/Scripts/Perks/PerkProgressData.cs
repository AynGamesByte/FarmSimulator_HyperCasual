using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [Serializable]
    public class PerkProgressData
    {
        public int DataVersion;
        public int AvailablePoints;
        public int LastGrantedPlayerLevel;
        public List<PerkLevelProgressData> PerkLevels =
            new List<PerkLevelProgressData>();

        public void EnsureDefaults()
        {
            AvailablePoints = Mathf.Max(0, AvailablePoints);
            LastGrantedPlayerLevel = Mathf.Max(0, LastGrantedPlayerLevel);

            if (PerkLevels == null)
                PerkLevels = new List<PerkLevelProgressData>();

            PerkId[] ids = (PerkId[])Enum.GetValues(typeof(PerkId));
            for (int i = 0; i < ids.Length; i++)
            {
                PerkLevelProgressData savedPerk = Find(ids[i]);
                if (savedPerk == null)
                    PerkLevels.Add(new PerkLevelProgressData(ids[i], 0));
                else
                    savedPerk.Level = Mathf.Max(0, savedPerk.Level);
            }
        }

        public int GetLevel(PerkId perkId)
        {
            EnsureDefaults();
            PerkLevelProgressData savedPerk = Find(perkId);
            return savedPerk != null ? Mathf.Max(0, savedPerk.Level) : 0;
        }

        public void SetLevel(PerkId perkId, int level)
        {
            EnsureDefaults();
            PerkLevelProgressData savedPerk = Find(perkId);
            if (savedPerk == null)
            {
                PerkLevels.Add(new PerkLevelProgressData(perkId, level));
                return;
            }

            savedPerk.Level = Mathf.Max(0, level);
        }

        private PerkLevelProgressData Find(PerkId perkId)
        {
            if (PerkLevels == null) return null;

            for (int i = 0; i < PerkLevels.Count; i++)
            {
                PerkLevelProgressData savedPerk = PerkLevels[i];
                if (savedPerk != null && savedPerk.PerkId == perkId)
                    return savedPerk;
            }

            return null;
        }
    }

    [Serializable]
    public class PerkLevelProgressData
    {
        public PerkId PerkId;
        public int Level;

        public PerkLevelProgressData()
        {
        }

        public PerkLevelProgressData(PerkId perkId, int level)
        {
            PerkId = perkId;
            Level = Mathf.Max(0, level);
        }
    }
}
