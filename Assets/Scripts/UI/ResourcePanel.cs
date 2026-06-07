using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MarsBase.Resources;
using System.Collections.Generic;

namespace MarsBase.UI
{
    public class ResourcePanel : MonoBehaviour
    {
        [Header("资源显示设置")]
        public List<ResourceType> displayedResources = new List<ResourceType>
        {
            ResourceType.Energy,
            ResourceType.IronOre,
            ResourceType.CopperOre,
            ResourceType.Water,
            ResourceType.Oxygen,
            ResourceType.Food
        };

        [Header("UI引用")]
        public Transform resourceContainer;
        public GameObject resourceItemPrefab;

        private Dictionary<ResourceType, ResourceItemUI> resourceItems = new Dictionary<ResourceType, ResourceItemUI>();

        private void Start()
        {
            InitializeResources();
            SubscribeToEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void InitializeResources()
        {
            if (resourceContainer == null || resourceItemPrefab == null) return;

            foreach (ResourceType type in displayedResources)
            {
                GameObject itemObj = Instantiate(resourceItemPrefab, resourceContainer);
                ResourceItemUI itemUI = itemObj.GetComponent<ResourceItemUI>();

                if (itemUI != null)
                {
                    itemUI.Initialize(type);
                    resourceItems[type] = itemUI;
                    UpdateResourceDisplay(type);
                }
            }
        }

        private void SubscribeToEvents()
        {
            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.OnResourceChanged += HandleResourceChanged;
            }
        }

        private void UnsubscribeFromEvents()
        {
            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.OnResourceChanged -= HandleResourceChanged;
            }
        }

        private void HandleResourceChanged(ResourceType type, float amount)
        {
            if (resourceItems.ContainsKey(type))
            {
                UpdateResourceDisplay(type);
            }
        }

        private void UpdateResourceDisplay(ResourceType type)
        {
            if (!resourceItems.ContainsKey(type) || ResourceManager.Instance == null)
                return;

            ResourceItemUI item = resourceItems[type];
            float amount = ResourceManager.Instance.GetResource(type);
            float cap = ResourceManager.Instance.GetResourceCap(type);
            float rate = ResourceManager.Instance.GetNetRate(type);

            item.UpdateDisplay(amount, cap, rate);
        }

        public void RefreshAll()
        {
            foreach (ResourceType type in displayedResources)
            {
                UpdateResourceDisplay(type);
            }
        }
    }
}
