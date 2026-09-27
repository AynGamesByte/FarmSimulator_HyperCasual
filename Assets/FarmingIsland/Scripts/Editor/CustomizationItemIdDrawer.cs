using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CryingSnow.FarmingIsland.Editor
{
    [CustomPropertyDrawer(typeof(CustomizationItemIdAttribute))]
    public sealed class CustomizationItemIdDrawer : PropertyDrawer
    {
        private const string DatabasePath =
            "Assets/FarmingIsland/Resources/Data/CustomizationDatabase.asset";

        private static CustomizationDatabase database;

        public override void OnGUI(
            Rect position,
            SerializedProperty property,
            GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            CustomizationItemIdAttribute itemAttribute =
                (CustomizationItemIdAttribute)attribute;
            List<string> ids = GetIds(itemAttribute.Categories);

            string currentValue = property.stringValue;
            if (!string.IsNullOrEmpty(currentValue)
                && !ids.Contains(currentValue))
            {
                ids.Add(currentValue);
            }

            string[] options = new string[ids.Count + 1];
            options[0] = "None";
            for (int i = 0; i < ids.Count; i++)
                options[i + 1] = ids[i];

            int currentIndex = string.IsNullOrEmpty(currentValue)
                ? 0
                : Mathf.Max(0, ids.IndexOf(currentValue) + 1);

            EditorGUI.BeginProperty(position, label, property);
            int selectedIndex = EditorGUI.Popup(
                position,
                label.text,
                currentIndex,
                options);
            property.stringValue = selectedIndex > 0
                ? ids[selectedIndex - 1]
                : string.Empty;
            EditorGUI.EndProperty();
        }

        private static List<string> GetIds(string[] categories)
        {
            if (database == null)
            {
                database = AssetDatabase.LoadAssetAtPath<CustomizationDatabase>(
                    DatabasePath);
            }

            var result = new List<string>();
            if (database == null || categories == null)
                return result;

            for (int i = 0; i < database.items.Count; i++)
            {
                CustomizationItem item = database.items[i];
                if (item == null
                    || item.IsUnequipItem
                    || string.IsNullOrEmpty(item.id))
                {
                    continue;
                }

                for (int categoryIndex = 0;
                     categoryIndex < categories.Length;
                     categoryIndex++)
                {
                    if (item.category != categories[categoryIndex])
                        continue;

                    result.Add(item.id);
                    break;
                }
            }

            return result;
        }
    }
}
