using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public enum FarmerAppearanceVariant
    {
        Automatic = 0,
        StrawHat = 1,
        FieldHat = 2,
        AuburnHair = 3,
        BrownHair = 4,
        SunHat = 5,
        TealJacket = 6,
        Custom = 100
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class CustomizationItemIdAttribute : PropertyAttribute
    {
        public string[] Categories { get; }

        public CustomizationItemIdAttribute(params string[] categories)
        {
            Categories = categories ?? Array.Empty<string>();
        }
    }

    [Serializable]
    public sealed class FarmerAppearancePreset
    {
        [SerializeField, CustomizationItemId("Faces")]
        private string faceItemId = "Male_Emotion_Happy_01";

        [SerializeField, CustomizationItemId("Hat", "Hairstyle")]
        private string headItemId = "Hat_14";

        [SerializeField, CustomizationItemId("Outwear")]
        private string outerwearItemId = "Outwear_34";

        [SerializeField, CustomizationItemId("Pants", "Shorts")]
        private string bottomsItemId = "Pants_06";

        [SerializeField, CustomizationItemId("Shoes")]
        private string shoesItemId = "Shoe_Sneakers_12";

        [SerializeField, CustomizationItemId("Gloves")]
        private string glovesItemId = "Gloves_07";

        public void CollectItemIds(List<string> destination)
        {
            if (destination == null) return;

            AddIfPresent(destination, faceItemId);
            AddIfPresent(destination, headItemId);
            AddIfPresent(destination, outerwearItemId);
            AddIfPresent(destination, bottomsItemId);
            AddIfPresent(destination, shoesItemId);
            AddIfPresent(destination, glovesItemId);
        }

        public static FarmerAppearancePreset Create(
            string faceItemId,
            string headItemId,
            string outerwearItemId)
        {
            return new FarmerAppearancePreset
            {
                faceItemId = faceItemId,
                headItemId = headItemId,
                outerwearItemId = outerwearItemId
            };
        }

        private static void AddIfPresent(
            List<string> destination,
            string itemId)
        {
            if (!string.IsNullOrWhiteSpace(itemId))
                destination.Add(itemId);
        }
    }

    [DisallowMultipleComponent]
    public sealed class FarmerAppearance : MonoBehaviour
    {
        private static readonly string[] HiddenBaseSlots =
        {
            "Faces",
            "Hairstyle",
            "Hat",
            "Face_Accessories",
            "Glasses",
            "Outwear",
            "Pants",
            "Shorts",
            "Shoes",
            "Gloves",
            "Socks",
            "Outfit",
            "Ears"
        };

        private static readonly FarmerAppearancePreset[] BuiltInPresets =
        {
            FarmerAppearancePreset.Create(
                "Male_Emotion_Happy_01",
                "Hat_14",
                "Outwear_34"),
            FarmerAppearancePreset.Create(
                "Male_Emotion_Neutral_02",
                "Hat_27",
                "Outwear_14"),
            FarmerAppearancePreset.Create(
                "Male_Emotion_Usual_01",
                "Hairstyle_Male_03",
                "Outwear_13"),
            FarmerAppearancePreset.Create(
                "Male_Emotion_Happy_02",
                "Hairstyle_Male_10",
                "Outwear_42"),
            FarmerAppearancePreset.Create(
                "Male_Emotion_Neutral_01",
                "Hat_39",
                "Outwear_35"),
            FarmerAppearancePreset.Create(
                "Male_Emotion_Usual_02",
                "Hairstyle_Male_04",
                "Outwear_27")
        };

        [SerializeField] private CustomizationDatabase database;
        [SerializeField] private PlayerCustomizationView customizationView;
        [SerializeField] private FarmerAppearanceVariant authoredPreview =
            FarmerAppearanceVariant.StrawHat;

        private readonly List<string> itemIds = new List<string>(8);
        private readonly List<CustomizationItem> items =
            new List<CustomizationItem>(8);

        public void ApplyForFarm(
            string stableFarmId,
            FarmerAppearanceVariant requestedVariant,
            FarmerAppearancePreset customPreset = null)
        {
            FarmerAppearanceVariant resolvedVariant = requestedVariant;
            if (resolvedVariant == FarmerAppearanceVariant.Automatic)
                resolvedVariant = ResolveAutomaticVariant(stableFarmId);

            FarmerAppearancePreset preset =
                resolvedVariant == FarmerAppearanceVariant.Custom
                    ? customPreset
                    : GetBuiltInPreset(resolvedVariant);

            if (preset == null)
                preset = BuiltInPresets[0];

            ApplyPreset(preset);
        }

        public void ApplyAuthoredPreview()
        {
            FarmerAppearancePreset preset = GetBuiltInPreset(authoredPreview);
            ApplyPreset(preset ?? BuiltInPresets[0]);
        }

        private void ApplyPreset(FarmerAppearancePreset preset)
        {
            ResolveReferences();
            if (customizationView == null || database == null || preset == null)
            {
                Debug.LogWarning(
                    "Farmer appearance is missing its customization view or database.",
                    this);
                return;
            }

            itemIds.Clear();
            items.Clear();
            preset.CollectItemIds(itemIds);

            for (int i = 0; i < itemIds.Count; i++)
            {
                CustomizationItem item = database.GetItemById(itemIds[i]);
                if (item != null)
                {
                    items.Add(item);
                    continue;
                }

                Debug.LogWarning(
                    $"Farmer appearance item '{itemIds[i]}' was not found.",
                    this);
            }

            customizationView.ApplyItems(items);
            customizationView.SetBaseSlotsVisible(
                HiddenBaseSlots,
                false);
        }

        private void ResolveReferences()
        {
            if (customizationView == null)
            {
                customizationView =
                    GetComponentInChildren<PlayerCustomizationView>(true);
            }

            if (database == null)
            {
                database = Resources.Load<CustomizationDatabase>(
                    "Data/CustomizationDatabase");
            }
        }

        private static FarmerAppearancePreset GetBuiltInPreset(
            FarmerAppearanceVariant variant)
        {
            int index = (int)variant - 1;
            return index >= 0 && index < BuiltInPresets.Length
                ? BuiltInPresets[index]
                : null;
        }

        private static FarmerAppearanceVariant ResolveAutomaticVariant(
            string stableFarmId)
        {
            uint hash = 2166136261u;
            string source = string.IsNullOrWhiteSpace(stableFarmId)
                ? "Farmer"
                : stableFarmId;

            for (int i = 0; i < source.Length; i++)
            {
                hash ^= source[i];
                hash *= 16777619u;
            }

            int index = (int)(hash % BuiltInPresets.Length);
            return (FarmerAppearanceVariant)(index + 1);
        }
    }
}
