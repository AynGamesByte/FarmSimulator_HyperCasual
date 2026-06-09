using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland.Editor
{
    public static class QuestSetupTool
    {
        private const string UIManagerPrefabPath = "Assets/FarmingIsland/Prefabs/UI/UIManager.prefab";

        [MenuItem("Tools/Farming Island/Setup Quest UI")]
        public static void SetupQuestUI()
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(UIManagerPrefabPath);

            try
            {
                Canvas canvas = prefabRoot.GetComponentInChildren<Canvas>(true);
                if (canvas == null)
                {
                    Debug.LogError("Quest setup failed: UIManager prefab has no Canvas.");
                    return;
                }

                QuestHUD questHUD = GetOrCreateQuestHUD(canvas.transform);
                QuestManager questManager = GetOrCreateQuestManager(prefabRoot);
                AssignQuestManager(questManager, questHUD);
                AddToHUDList(prefabRoot.GetComponent<UIManager>(), questHUD.gameObject);

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, UIManagerPrefabPath);
                Debug.Log("Quest UI setup completed for UIManager prefab.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static QuestHUD GetOrCreateQuestHUD(Transform canvas)
        {
            Transform existing = canvas.Find("QuestHUD");
            if (existing != null)
                return existing.GetComponent<QuestHUD>();

            GameObject root = CreateUIObject("QuestHUD", canvas);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 1f);
            rootRect.anchorMax = new Vector2(0.5f, 1f);
            rootRect.pivot = new Vector2(0.5f, 1f);
            rootRect.anchoredPosition = new Vector2(0f, -48f);
            rootRect.sizeDelta = new Vector2(520f, 118f);

            Image background = root.AddComponent<Image>();
            background.raycastTarget = false;
            background.color = new Color(0f, 0f, 0f, 0.72f);

            QuestHUD questHUD = root.AddComponent<QuestHUD>();

            TMP_Text title = CreateText("TitleText", root.transform, new Vector2(24f, -18f), new Vector2(360f, 38f), 30f, TextAlignmentOptions.Left);
            TMP_Text progress = CreateText("ProgressText", root.transform, new Vector2(24f, -58f), new Vector2(220f, 32f), 24f, TextAlignmentOptions.Left);
            TMP_Text reward = CreateText("RewardText", root.transform, new Vector2(-24f, -58f), new Vector2(140f, 32f), 24f, TextAlignmentOptions.Right);

            GameObject fillRoot = CreateUIObject("ProgressFill", root.transform);
            RectTransform fillRect = fillRoot.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 0f);
            fillRect.pivot = new Vector2(0f, 0f);
            fillRect.anchoredPosition = new Vector2(24f, 18f);
            fillRect.sizeDelta = new Vector2(-48f, 10f);

            Image fill = fillRoot.AddComponent<Image>();
            fill.raycastTarget = false;
            fill.color = new Color(0.47f, 0.84f, 0.28f, 1f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 0f;

            SerializedObject hudObject = new SerializedObject(questHUD);
            hudObject.FindProperty("titleText").objectReferenceValue = title;
            hudObject.FindProperty("progressText").objectReferenceValue = progress;
            hudObject.FindProperty("rewardText").objectReferenceValue = reward;
            hudObject.FindProperty("progressFill").objectReferenceValue = fill;
            hudObject.ApplyModifiedPropertiesWithoutUndo();

            return questHUD;
        }

        private static QuestManager GetOrCreateQuestManager(GameObject prefabRoot)
        {
            QuestManager questManager = prefabRoot.GetComponent<QuestManager>();
            return questManager != null ? questManager : prefabRoot.AddComponent<QuestManager>();
        }

        private static void AssignQuestManager(QuestManager questManager, QuestHUD questHUD)
        {
            SerializedObject managerObject = new SerializedObject(questManager);
            managerObject.FindProperty("questHUD").objectReferenceValue = questHUD;

            SerializedProperty quests = managerObject.FindProperty("quests");
            if (quests.arraySize == 0)
            {
                List<QuestStep> defaults = CreateDefaultQuests();
                quests.arraySize = defaults.Count;

                for (int i = 0; i < defaults.Count; i++)
                {
                    SerializedProperty item = quests.GetArrayElementAtIndex(i);
                    item.FindPropertyRelative("type").enumValueIndex = (int)defaults[i].Type;
                    item.FindPropertyRelative("title").stringValue = defaults[i].RawTitle;
                    item.FindPropertyRelative("targetAmount").intValue = defaults[i].TargetAmount;
                    item.FindPropertyRelative("rewardCoins").intValue = defaults[i].RewardCoins;
                }
            }

            managerObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static List<QuestStep> CreateDefaultQuests()
        {
            return new List<QuestStep>
            {
                new QuestStep(QuestType.PlantCrop, "Plant crops", 5, 50),
                new QuestStep(QuestType.WaterCrop, "Water crops", 5, 50),
                new QuestStep(QuestType.HarvestCrop, "Harvest crops", 5, 75),
                new QuestStep(QuestType.SellItem, "Sell items", 5, 100),
                new QuestStep(QuestType.UnlockIsland, "Unlock a new island", 1, 150),
                new QuestStep(QuestType.UpgradeSilo, "Upgrade the silo", 1, 100),
                new QuestStep(QuestType.HireFarmer, "Hire a farmer", 1, 150),
                new QuestStep(QuestType.CollectAnimalProduct, "Collect animal product", 1, 100),
                new QuestStep(QuestType.CatchFish, "Catch a fish", 1, 150)
            };
        }

        private static void AddToHUDList(UIManager uiManager, GameObject hud)
        {
            if (uiManager == null) return;

            SerializedObject uiObject = new SerializedObject(uiManager);
            SerializedProperty huds = uiObject.FindProperty("huds");

            for (int i = 0; i < huds.arraySize; i++)
            {
                if (huds.GetArrayElementAtIndex(i).objectReferenceValue == hud)
                    return;
            }

            huds.InsertArrayElementAtIndex(huds.arraySize);
            huds.GetArrayElementAtIndex(huds.arraySize - 1).objectReferenceValue = hud;
            uiObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            obj.layer = parent.gameObject.layer;
            obj.transform.SetParent(parent, false);
            return obj;
        }

        private static TMP_Text CreateText(string name, Transform parent, Vector2 anchoredPosition, Vector2 size, float fontSize, TextAlignmentOptions alignment)
        {
            GameObject obj = CreateUIObject(name, parent);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(alignment == TextAlignmentOptions.Right ? 1f : 0f, 1f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(alignment == TextAlignmentOptions.Right ? 1f : 0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
            text.raycastTarget = false;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = alignment;
            text.text = name;
            text.enableWordWrapping = false;

            return text;
        }
    }
}
