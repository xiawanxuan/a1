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

        private float updateTimer = 0f;
        private float updateInterval = 0.2f;
        private bool resourcesDirty = false;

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

        private void OnDestroy()
        {
            OnResourceChanged = null;
            OnResourcesUpdated = null;

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeResources()
        {
            foreach (ResourceAmount amount in startingResources)
            {
                if (amount == null) continue;
                resources[amount.type] = amount.amount;
                resourceCaps[amount.type] = amount.cap;
                productionRates[amount.type] = 0f;
                consumptionRates[amount.type] = 0f;
            }

            EnsureAllResourcesExist();
        }

        private void EnsureAllResourcesExist()
        {
            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
            {
                if (!resources.ContainsKey(type))
                {
                    resources[type] = 0f;
                    resourceCaps[type] = 1000f;
                    productionRates[type] = 0f;
                    consumptionRates[type] = 0f;
                }
            }
        }

        private void Update()
        {
            if (Core.GameManager.Instance != null && Core.GameManager.Instance.IsPaused)
                return;

            updateTimer += Time.deltaTime;
            if (updateTimer >= updateInterval)
            {
                updateTimer = 0f;
                if (resourcesDirty)
                {
                    resourcesDirty = false;
                    OnResourcesUpdated?.Invoke();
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
            if (amount <= 0) return true;
            return GetResource(type) >= amount - 0.001f;
        }

        public bool HasResources(List<ResourceAmount> amounts)
        {
            if (amounts == null || amounts.Count == 0) return true;

            foreach (ResourceAmount amount in amounts)
            {
                if (amount == null) continue;
                if (!HasResource(amount.type, amount.amount))
                    return false;
            }
            return true;
        }

        public bool HasResources(ResourceAmount[] amounts)
        {
            if (amounts == null || amounts.Length == 0) return true;

            foreach (ResourceAmount amount in amounts)
            {
                if (amount == null) continue;
                if (!HasResource(amount.type, amount.amount))
                    return false;
            }
            return true;
        }

        public void AddResource(ResourceType type, float amount)
        {
            if (amount == 0) return;

            if (!resources.ContainsKey(type))
            {
                EnsureResourceTypeExists(type);
            }

            float cap = resourceCaps[type];
            float newAmount = Mathf.Clamp(resources[type] + amount, 0f, cap);
            float actualChange = newAmount - resources[type];

            if (Mathf.Abs(actualChange) > 0.0001f)
            {
                resources[type] = newAmount;
                resourcesDirty = true;
                OnResourceChanged?.Invoke(type, resources[type]);
            }
        }

        public bool SpendResource(ResourceType type, float amount)
        {
            if (amount <= 0f) return true;
            if (!HasResource(type, amount)) return false;

            resources[type] -= amount;
            if (resources[type] < 0f) resources[type] = 0f;

            resourcesDirty = true;
            OnResourceChanged?.Invoke(type, resources[type]);
            return true;
        }

        public bool SpendResources(List<ResourceAmount> amounts)
        {
            if (!HasResources(amounts)) return false;

            foreach (ResourceAmount amount in amounts)
            {
                if (amount == null) continue;
                if (amount.amount <= 0) continue;
                resources[amount.type] -= amount.amount;
                if (resources[amount.type] < 0f) resources[amount.type] = 0f;
                resourcesDirty = true;
                OnResourceChanged?.Invoke(amount.type, resources[amount.type]);
            }

            return true;
        }

        public bool SpendResources(ResourceAmount[] amounts)
        {
            if (!HasResources(amounts)) return false;

            foreach (ResourceAmount amount in amounts)
            {
                if (amount == null) continue;
                if (amount.amount <= 0) continue;
                resources[amount.type] -= amount.amount;
                if (resources[amount.type] < 0f) resources[amount.type] = 0f;
                resourcesDirty = true;
                OnResourceChanged?.Invoke(amount.type, resources[amount.type]);
            }

            return true;
        }

        public void SetProductionRate(ResourceType type, float rate)
        {
            if (!productionRates.ContainsKey(type))
                EnsureResourceTypeExists(type);

            productionRates[type] = Mathf.Max(0, rate);
            resourcesDirty = true;
        }

        public void AddProductionRate(ResourceType type, float rate)
        {
            if (rate <= 0f) return;

            if (!productionRates.ContainsKey(type))
                EnsureResourceTypeExists(type);

            productionRates[type] += rate;
            resourcesDirty = true;
        }

        public void RemoveProductionRate(ResourceType type, float rate)
        {
            if (rate <= 0f) return;

            if (productionRates.ContainsKey(type))
            {
                productionRates[type] = Mathf.Max(0, productionRates[type] - rate);
                resourcesDirty = true;
            }
        }

        public void SetConsumptionRate(ResourceType type, float rate)
        {
            if (!consumptionRates.ContainsKey(type))
                EnsureResourceTypeExists(type);

            consumptionRates[type] = Mathf.Max(0, rate);
            resourcesDirty = true;
        }

        public void AddConsumptionRate(ResourceType type, float rate)
        {
            if (rate <= 0f) return;

            if (!consumptionRates.ContainsKey(type))
                EnsureResourceTypeExists(type);

            consumptionRates[type] += rate;
            resourcesDirty = true;
        }

        public void RemoveConsumptionRate(ResourceType type, float rate)
        {
            if (rate <= 0f) return;

            if (consumptionRates.ContainsKey(type))
            {
                consumptionRates[type] = Mathf.Max(0, consumptionRates[type] - rate);
                resourcesDirty = true;
            }
        }

        public void IncreaseCap(ResourceType type, float amount)
        {
            if (amount <= 0f) return;

            if (!resourceCaps.ContainsKey(type))
                EnsureResourceTypeExists(type);

            resourceCaps[type] += amount;
            resourcesDirty = true;
        }

        public void DecreaseCap(ResourceType type, float amount)
        {
            if (amount <= 0f) return;
            if (!resourceCaps.ContainsKey(type)) return;

            resourceCaps[type] = Mathf.Max(100f, resourceCaps[type] - amount);

            if (resources[type] > resourceCaps[type])
            {
                resources[type] = resourceCaps[type];
                OnResourceChanged?.Invoke(type, resources[type]);
            }

            resourcesDirty = true;
        }

        private void EnsureResourceTypeExists(ResourceType type)
        {
            if (!resources.ContainsKey(type))
            {
                resources[type] = 0f;
                resourceCaps[type] = 1000f;
                productionRates[type] = 0f;
                consumptionRates[type] = 0f;
            }
        }

        public Dictionary<ResourceType, float> GetAllResources()
        {
            return new Dictionary<ResourceType, float>(resources);
        }

        public Dictionary<ResourceType, float> GetAllCaps()
        {
            return new Dictionary<ResourceType, float>(resourceCaps);
        }

        public void TriggerResourcesUpdate()
        {
            resourcesDirty = true;
        }

        public void ResetAllResources()
        {
            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
            {
                resources[type] = 0f;
                productionRates[type] = 0f;
                consumptionRates[type] = 0f;
                resourceCaps[type] = 1000f;
                OnResourceChanged?.Invoke(type, 0f);
            }
            resourcesDirty = true;
        }

        public bool IsEnergySufficient(float energyRequired)
        {
            if (energyRequired <= 0f) return true;
            float energyAvailable = GetResource(ResourceType.Energy);
            float energyProduction = GetProductionRate(ResourceType.Energy);
            float energyConsumption = GetConsumptionRate(ResourceType.Energy);
            float netEnergy = energyProduction - energyConsumption;

            if (netEnergy >= 0f) return true;
            return energyAvailable > 0.1f;
        }

        public float GetResourceRatio(ResourceType type)
        {
            float cap = GetResourceCap(type);
            if (cap <= 0f) return 0f;
            return Mathf.Clamp01(GetResource(type) / cap);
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
