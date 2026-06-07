using System.Collections.Generic;
using UnityEngine;

namespace MarsBase.Resources
{
    public class ResourceManager : MonoBehaviour
    {
        public static ResourceManager Instance { get; private set; }

        [Header("初始资源")]
        [SerializeField] private List<ResourceAmount> startingResources = new List<ResourceAmount>();

        private Dictionary<ResourceType, float> resources = new Dictionary<ResourceType, float>();
        private Dictionary<ResourceType, float> resourceCaps = new Dictionary<ResourceType, float>();
        private Dictionary<ResourceType, float> productionRates = new Dictionary<ResourceType, float>();
        private Dictionary<ResourceType, float> consumptionRates = new Dictionary<ResourceType, float>();

        public System.Action<ResourceType, float> OnResourceChanged;
        public System.Action OnResourcesUpdated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeResources();
        }

        private void InitializeResources()
        {
            foreach (ResourceAmount amount in startingResources)
            {
                resources[amount.type] = amount.amount;
                resourceCaps[amount.type] = amount.cap;
                productionRates[amount.type] = 0f;
                consumptionRates[amount.type] = 0f;
            }
        }

        private void Update()
        {
            if (Core.GameManager.Instance == null || Core.GameManager.Instance.IsPaused) return;
            UpdateResourceRates();
        }

        private void UpdateResourceRates()
        {
            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
            {
                if (!resources.ContainsKey(type)) continue;

                float netRate = productionRates[type] - consumptionRates[type];
                if (Mathf.Abs(netRate) > 0.001f)
                {
                    float change = netRate * Time.deltaTime;
                    AddResource(type, change);
                }
            }
        }

        public float GetResource(ResourceType type)
        {
            resources.TryGetValue(type, out float amount);
            return amount;
        }

        public float GetResourceCap(ResourceType type)
        {
            resourceCaps.TryGetValue(type, out float cap);
            return cap;
        }

        public float GetProductionRate(ResourceType type)
        {
            productionRates.TryGetValue(type, out float rate);
            return rate;
        }

        public float GetConsumptionRate(ResourceType type)
        {
            consumptionRates.TryGetValue(type, out float rate);
            return rate;
        }

        public float GetNetRate(ResourceType type)
        {
            return GetProductionRate(type) - GetConsumptionRate(type);
        }

        public bool HasResource(ResourceType type, float amount)
        {
            return GetResource(type) >= amount;
        }

        public bool HasResources(List<ResourceAmount> amounts)
        {
            foreach (ResourceAmount amount in amounts)
            {
                if (!HasResource(amount.type, amount.amount))
                    return false;
            }
            return true;
        }

        public void AddResource(ResourceType type, float amount)
        {
            if (!resources.ContainsKey(type))
            {
                resources[type] = 0;
                resourceCaps[type] = 1000;
                productionRates[type] = 0;
                consumptionRates[type] = 0;
            }

            resources[type] = Mathf.Clamp(resources[type] + amount, 0, resourceCaps[type]);
            OnResourceChanged?.Invoke(type, resources[type]);
            OnResourcesUpdated?.Invoke();
        }

        public bool SpendResource(ResourceType type, float amount)
        {
            if (!HasResource(type, amount)) return false;

            resources[type] -= amount;
            OnResourceChanged?.Invoke(type, resources[type]);
            OnResourcesUpdated?.Invoke();
            return true;
        }

        public bool SpendResources(List<ResourceAmount> amounts)
        {
            if (!HasResources(amounts)) return false;

            foreach (ResourceAmount amount in amounts)
            {
                resources[amount.type] -= amount.amount;
                OnResourceChanged?.Invoke(amount.type, resources[amount.type]);
            }
            OnResourcesUpdated?.Invoke();
            return true;
        }

        public void SetProductionRate(ResourceType type, float rate)
        {
            productionRates[type] = Mathf.Max(0, rate);
        }

        public void AddProductionRate(ResourceType type, float rate)
        {
            if (!productionRates.ContainsKey(type))
                productionRates[type] = 0;
            productionRates[type] += rate;
        }

        public void RemoveProductionRate(ResourceType type, float rate)
        {
            if (productionRates.ContainsKey(type))
            {
                productionRates[type] = Mathf.Max(0, productionRates[type] - rate);
            }
        }

        public void SetConsumptionRate(ResourceType type, float rate)
        {
            consumptionRates[type] = Mathf.Max(0, rate);
        }

        public void AddConsumptionRate(ResourceType type, float rate)
        {
            if (!consumptionRates.ContainsKey(type))
                consumptionRates[type] = 0;
            consumptionRates[type] += rate;
        }

        public void RemoveConsumptionRate(ResourceType type, float rate)
        {
            if (consumptionRates.ContainsKey(type))
            {
                consumptionRates[type] = Mathf.Max(0, consumptionRates[type] - rate);
            }
        }

        public void IncreaseCap(ResourceType type, float amount)
        {
            if (!resourceCaps.ContainsKey(type))
                resourceCaps[type] = 1000;
            resourceCaps[type] += amount;
        }

        public void DecreaseCap(ResourceType type, float amount)
        {
            if (resourceCaps.ContainsKey(type))
            {
                resourceCaps[type] = Mathf.Max(100, resourceCaps[type] - amount);
                if (resources[type] > resourceCaps[type])
                {
                    resources[type] = resourceCaps[type];
                }
            }
        }

        public Dictionary<ResourceType, float> GetAllResources()
        {
            return new Dictionary<ResourceType, float>(resources);
        }
    }

    [System.Serializable]
    public class ResourceAmount
    {
        public ResourceType type;
        public float amount;
        public float cap = 1000f;
    }
}
