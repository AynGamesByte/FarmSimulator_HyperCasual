using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class PlayerCustomizationView : MonoBehaviour
    {
        private const string EquippedSuffix = "_Equipped";

        [SerializeField] private Transform modelRoot;
        [SerializeField] private bool hideBaseSlotRenderers = true;

        private readonly Dictionary<string, GameObject> spawnedItems = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, List<Renderer>> baseRenderersByGroup = new Dictionary<string, List<Renderer>>();
        private readonly Dictionary<string, Transform> bonesByName = new Dictionary<string, Transform>();
        private readonly List<CustomizationItem> itemsBuffer = new List<CustomizationItem>();

        private bool bonesCached;

        private void Awake()
        {
            ResolveModelRoot();
            CacheBones();
        }

        public void ApplyItems(IEnumerable<CustomizationItem> items)
        {
            ClearSpawnedItems();
            RestoreBaseRenderers();

            if (items == null) return;

            itemsBuffer.Clear();
            CustomizationItem costume = null;
            CustomizationItem hat = null;

            foreach (CustomizationItem item in items)
            {
                if (item == null) continue;

                string groupId = CustomizationDatabase.GetEquipGroup(item);
                if (groupId == "Costume")
                    costume = item;
                else if (groupId == "Hat")
                    hat = item;
                else
                    itemsBuffer.Add(item);
            }

            bool visibleHat = hat != null && !hat.IsUnequipItem;
            for (int i = 0; i < itemsBuffer.Count; i++)
            {
                CustomizationItem item = itemsBuffer[i];
                string groupId = CustomizationDatabase.GetEquipGroup(item);
                if (costume != null && !CustomizationDatabase.CanEquipAlongsideCostume(groupId))
                    continue;

                if (visibleHat && (groupId == "Hair" || groupId == "HeadAccessory"))
                    continue;

                ApplyItem(item);
            }

            if (hat != null && costume == null)
                ApplyItem(hat);

            if (costume != null)
                ApplyItem(costume);
        }

        public void PreviewItem(CustomizationItem item)
        {
            ApplyItem(item);
        }

        public void SetBaseSlotsVisible(
            IEnumerable<string> slotNames,
            bool visible)
        {
            if (slotNames == null) return;

            ResolveModelRoot();
            CacheBones();
            foreach (string slotName in slotNames)
                SetBaseGroupVisible(slotName, visible);
        }

        private void ApplyItem(CustomizationItem item)
        {
            if (item == null) return;

            ResolveModelRoot();
            CacheBones();

            if (modelRoot == null)
            {
                Debug.LogWarning("PlayerCustomizationView could not find Base_Model root.");
                return;
            }

            string groupId = CustomizationDatabase.GetEquipGroup(item);

            if (item.IsUnequipItem)
            {
                ClearGroup(groupId);
                SetBaseGroupVisible(groupId, false);
                return;
            }

            if (item.prefab == null) return;

            ClearConflictingGroups(groupId);
            ClearGroup(groupId);
            SetBaseGroupVisible(groupId, false);

            GameObject itemRoot = new GameObject(item.id + EquippedSuffix);
            itemRoot.transform.SetParent(modelRoot, false);
            spawnedItems[groupId] = itemRoot;

            int rendererCount = CopySkinnedRenderers(item, itemRoot.transform);
            if (rendererCount == 0)
                rendererCount = CopyStaticRenderers(item, itemRoot.transform);

            if (rendererCount == 0)
                Debug.LogWarning($"Customization item '{item.id}' does not contain renderers.");
        }

        private int CopySkinnedRenderers(CustomizationItem item, Transform parent)
        {
            SkinnedMeshRenderer[] sources = item.prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            int copiedCount = 0;

            for (int i = 0; i < sources.Length; i++)
            {
                SkinnedMeshRenderer source = sources[i];
                if (source.sharedMesh == null) continue;

                GameObject rendererObject = new GameObject(source.name);
                rendererObject.transform.SetParent(parent, false);
                CopyLocalTransform(source.transform, rendererObject.transform);

                SkinnedMeshRenderer target = rendererObject.AddComponent<SkinnedMeshRenderer>();
                target.sharedMesh = source.sharedMesh;
                target.sharedMaterials = source.sharedMaterials;
                target.localBounds = source.localBounds;
                target.quality = source.quality;
                target.updateWhenOffscreen = source.updateWhenOffscreen;
                target.shadowCastingMode = source.shadowCastingMode;
                target.receiveShadows = source.receiveShadows;
                target.lightProbeUsage = source.lightProbeUsage;
                target.reflectionProbeUsage = source.reflectionProbeUsage;
                target.probeAnchor = source.probeAnchor;
                target.rootBone = FindBone(source.rootBone != null ? source.rootBone.name : "Root");
                target.bones = RemapBones(source.bones);

                copiedCount++;
            }

            return copiedCount;
        }

        private int CopyStaticRenderers(CustomizationItem item, Transform parent)
        {
            MeshFilter[] filters = item.prefab.GetComponentsInChildren<MeshFilter>(true);
            int copiedCount = 0;

            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter sourceFilter = filters[i];
                MeshRenderer sourceRenderer = sourceFilter.GetComponent<MeshRenderer>();

                if (sourceFilter.sharedMesh == null || sourceRenderer == null)
                    continue;

                GameObject rendererObject = new GameObject(sourceFilter.name);
                rendererObject.transform.SetParent(parent, false);
                CopyLocalTransform(sourceFilter.transform, rendererObject.transform);

                MeshFilter targetFilter = rendererObject.AddComponent<MeshFilter>();
                targetFilter.sharedMesh = sourceFilter.sharedMesh;

                MeshRenderer targetRenderer = rendererObject.AddComponent<MeshRenderer>();
                targetRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
                targetRenderer.shadowCastingMode = sourceRenderer.shadowCastingMode;
                targetRenderer.receiveShadows = sourceRenderer.receiveShadows;
                targetRenderer.lightProbeUsage = sourceRenderer.lightProbeUsage;
                targetRenderer.reflectionProbeUsage = sourceRenderer.reflectionProbeUsage;
                targetRenderer.probeAnchor = sourceRenderer.probeAnchor;

                copiedCount++;
            }

            return copiedCount;
        }

        private Transform[] RemapBones(Transform[] sourceBones)
        {
            if (sourceBones == null || sourceBones.Length == 0)
                return sourceBones;

            Transform[] mappedBones = new Transform[sourceBones.Length];

            for (int i = 0; i < sourceBones.Length; i++)
            {
                Transform sourceBone = sourceBones[i];
                mappedBones[i] = sourceBone != null ? FindBone(sourceBone.name) : null;

                if (mappedBones[i] == null)
                    mappedBones[i] = modelRoot;
            }

            return mappedBones;
        }

        private Transform FindBone(string boneName)
        {
            if (string.IsNullOrEmpty(boneName)) return modelRoot;

            string normalizedName = NormalizeName(boneName);
            return bonesByName.TryGetValue(normalizedName, out Transform bone) ? bone : modelRoot;
        }

        private void ClearSpawnedItems()
        {
            ResolveModelRoot();
            if (modelRoot != null)
            {
                for (int i = modelRoot.childCount - 1; i >= 0; i--)
                {
                    GameObject child = modelRoot.GetChild(i).gameObject;
                    if (!child.name.EndsWith(
                            EquippedSuffix,
                            System.StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (Application.isPlaying)
                    {
                        child.SetActive(false);
                        Destroy(child);
                    }
                    else
                    {
                        DestroyImmediate(child);
                    }
                }
            }

            spawnedItems.Clear();
        }

        private void ClearGroup(string groupId)
        {
            if (string.IsNullOrEmpty(groupId)) return;

            if (spawnedItems.TryGetValue(groupId, out GameObject spawnedItem) && spawnedItem != null)
                Destroy(spawnedItem);

            spawnedItems.Remove(groupId);
            SetBaseGroupVisible(groupId, true);
        }

        private void ClearConflictingGroups(string groupId)
        {
            if (groupId != "Costume"
                && !CustomizationDatabase.CanEquipAlongsideCostume(groupId)
                && spawnedItems.ContainsKey("Costume"))
            {
                ClearGroup("Costume");
                RestoreBaseRenderers();
            }

            string[] conflictingGroups = CustomizationDatabase.GetConflictingEquipGroups(groupId);
            for (int i = 0; i < conflictingGroups.Length; i++)
            {
                ClearGroup(conflictingGroups[i]);
                SetBaseGroupVisible(conflictingGroups[i], false);
            }
        }

        private void SetBaseGroupVisible(string groupId, bool visible)
        {
            if (!hideBaseSlotRenderers || string.IsNullOrEmpty(groupId)) return;

            List<Renderer> renderers = GetBaseRenderers(groupId);
            for (int i = 0; i < renderers.Count; i++)
            {
                if (renderers[i] != null)
                    renderers[i].enabled = visible;
            }
        }

        private void RestoreBaseRenderers()
        {
            foreach (var pair in baseRenderersByGroup)
            {
                List<Renderer> renderers = pair.Value;
                for (int i = 0; i < renderers.Count; i++)
                {
                    if (renderers[i] != null)
                        renderers[i].enabled = true;
                }
            }
        }

        private List<Renderer> GetBaseRenderers(string groupId)
        {
            if (baseRenderersByGroup.TryGetValue(groupId, out List<Renderer> renderers))
                return renderers;

            renderers = new List<Renderer>();
            string[] slots = CustomizationDatabase.GetAttachmentSlotsForGroup(groupId);

            for (int i = 0; i < slots.Length; i++)
            {
                Transform slot = FindChildByName(modelRoot, slots[i]);
                if (slot == null) continue;

                Renderer[] slotRenderers = slot.GetComponentsInChildren<Renderer>(true);
                for (int j = 0; j < slotRenderers.Length; j++)
                    renderers.Add(slotRenderers[j]);
            }

            baseRenderersByGroup[groupId] = renderers;
            return renderers;
        }

        private void CacheBones()
        {
            if (bonesCached || modelRoot == null) return;

            bonesByName.Clear();
            Transform[] bones = modelRoot.GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < bones.Length; i++)
            {
                string normalizedName = NormalizeName(bones[i].name);
                if (!bonesByName.ContainsKey(normalizedName))
                    bonesByName.Add(normalizedName, bones[i]);
            }

            bonesCached = true;
        }

        private void ResolveModelRoot()
        {
            if (modelRoot != null) return;

            Transform[] children = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == "Base_Model" && HasKnownCustomizationSlot(children[i]))
                {
                    modelRoot = children[i];
                    return;
                }
            }

            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == "Base_Model")
                {
                    modelRoot = children[i];
                    return;
                }
            }
        }

        private bool HasKnownCustomizationSlot(Transform root)
        {
            return FindChildByName(root, "Body") != null
                || FindChildByName(root, "Hat") != null
                || FindChildByName(root, "Pants") != null
                || FindChildByName(root, "Shoes") != null;
        }

        private Transform FindChildByName(Transform root, string childName)
        {
            if (root == null || string.IsNullOrEmpty(childName)) return null;

            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            string normalizedChildName = NormalizeName(childName);

            for (int i = 0; i < children.Length; i++)
            {
                if (NormalizeName(children[i].name) == normalizedChildName)
                    return children[i];
            }

            return null;
        }

        private void CopyLocalTransform(Transform source, Transform target)
        {
            target.localPosition = source.localPosition;
            target.localRotation = source.localRotation;
            target.localScale = source.localScale;
        }

        private string NormalizeName(string value)
        {
            return value.Replace(" ", string.Empty).Replace("_", string.Empty);
        }
    }
}
