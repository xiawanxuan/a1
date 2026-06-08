using UnityEngine;
using System.Collections.Generic;
using MarsBase.Resources;
using MarsBase.Settings;

namespace MarsBase.Buildings
{
    public class Building : MonoBehaviour
    {
        [Header("数据")]
        public BuildingData data;
        public int currentLevel = 1;
        public BuildingState state = BuildingState.Constructing;

        [Header("位置")]
        public Vector2Int gridPosition;
        public int rotation = 0;

        [Header("升级")]
        public bool isUpgrading = false;
        public int upgradingToLevel = 0;

        [Header("生产状态")]
        public bool productionPaused = false;
        public float productionEfficiency = 1f;

        private float constructionProgress = 0f;
        private float productionTimer = 0f;
        private bool effectsApplied = false;
        private bool hasCollider = false;
        private float lastProductionCheck = 0f;
        private float productionCheckInterval = 0.5f;

        private ResourceAmount[] cachedProduction;
        private ResourceAmount[] cachedConsumption;
        private float cachedEnergyProduction;
        private float cachedEnergyConsumption;
        private bool cacheDirty = true;

        private ResourceAmount[] lastRegisteredProduction;
        private ResourceAmount[] lastRegisteredConsumption;
        private float lastRegisteredEnergyProduction;
        private float lastRegisteredEnergyConsumption;
        private float lastRegisteredEfficiency = 0f;

        public System.Action<Building> OnBuildingStateChanged;
        public System.Action<Building> OnBuildingLevelUp;
        public System.Action<Building> OnBuildingDestroyed;
        public System.Action<Building> OnConstructionComplete;
        public System.Action<Building> OnProductionStateChanged;

        public float ConstructionProgress => constructionProgress;
        public bool IsConstructing => state == BuildingState.Constructing;
        public bool IsActive => state == BuildingState.Active;
        public bool CanProduce => state == BuildingState.Active && !productionPaused && productionEfficiency > 0.01f;

        private void Update()
        {
            if (Core.GameManager.Instance != null && Core.GameManager.Instance.IsPaused)
                return;

            if (state == BuildingState.Constructing)
            {
                UpdateConstruction();
            }
            else if (state == BuildingState.Active)
            {
                UpdateProductionLogic();
            }
        }

        private void UpdateConstruction()
        {
            float buildTime = GetCurrentBuildTime();
            if (buildTime <= 0f)
            {
                CompleteConstruction();
                return;
            }

            constructionProgress += Time.deltaTime / buildTime;

            if (constructionProgress >= 1f)
            {
                constructionProgress = 1f;
                CompleteConstruction();
            }
        }

        private void CompleteConstruction()
        {
            if (isUpgrading)
            {
                CompleteUpgrade();
            }
            else
            {
                SetState(BuildingState.Active);
                OnConstructionComplete?.Invoke(this);
            }
        }

        private void UpdateProductionLogic()
        {
            if (productionPaused) return;
            if (data == null) return;

            productionTimer += Time.deltaTime;
            lastProductionCheck += Time.deltaTime;

            if (lastProductionCheck >= productionCheckInterval)
            {
                lastProductionCheck = 0f;
                UpdateProductionEfficiency();
            }

            if (productionEfficiency > 0.01f)
            {
                ProcessProduction(Time.deltaTime * productionEfficiency);
            }
        }

        private void UpdateProductionEfficiency()
        {
            if (ResourceManager.Instance == null || data == null)
            {
                if (productionEfficiency > 0.001f)
                {
                    UpdateProductionRatesForEfficiency(0f);
                    productionEfficiency = 0f;
                    OnProductionStateChanged?.Invoke(this);
                }
                return;
            }

            float minEfficiency = 1f;
            bool hasInputResources = true;

            ResourceAmount[] consumptions = GetCachedConsumption();
            foreach (ResourceAmount cons in consumptions)
            {
                if (cons == null || cons.amount <= 0.001f) continue;

                float available = ResourceManager.Instance.GetResource(cons.type);
                float neededPerSecond = cons.amount;

                if (available <= 0.001f)
                {
                    hasInputResources = false;
                    break;
                }

                float canRunSeconds = available / neededPerSecond;
                float efficiency = Mathf.Clamp01(canRunSeconds / productionCheckInterval);
                if (efficiency < minEfficiency)
                {
                    minEfficiency = efficiency;
                }
            }

            float energyCons = GetCachedEnergyConsumption();
            if (energyCons > 0.001f)
            {
                float energyAvailable = ResourceManager.Instance.GetResource(ResourceType.Energy);
                float energyProduction = ResourceManager.Instance.GetProductionRate(ResourceType.Energy);
                float energyConsumption = ResourceManager.Instance.GetConsumptionRate(ResourceType.Energy);
                float netEnergy = energyProduction - energyConsumption;

                if (netEnergy < -0.001f && energyAvailable <= 0.1f)
                {
                    hasInputResources = false;
                }
                else if (energyAvailable <= 0.001f)
                {
                    hasInputResources = false;
                }
            }

            float targetEfficiency = hasInputResources ? Mathf.Clamp01(minEfficiency) : 0f;
            float newEfficiency = Mathf.Lerp(productionEfficiency, targetEfficiency, Time.deltaTime * 2f);

            if (Mathf.Abs(newEfficiency - productionEfficiency) > 0.001f)
            {
                UpdateProductionRatesForEfficiency(newEfficiency);
                productionEfficiency = newEfficiency;

                if ((productionEfficiency <= 0.001f && targetEfficiency <= 0.001f) || 
                    (productionEfficiency > 0.001f && targetEfficiency > 0.001f))
                {
                }
                else
                {
                    OnProductionStateChanged?.Invoke(this);
                }
            }
        }

        private void UpdateProductionRatesForEfficiency(float newEfficiency)
        {
            if (!effectsApplied || ResourceManager.Instance == null) return;
            if (lastRegisteredProduction == null) return;

            float efficiencyDelta = newEfficiency - lastRegisteredEfficiency;
            if (Mathf.Abs(efficiencyDelta) < 0.001f) return;

            ResourceManager rm = ResourceManager.Instance;

            if (lastRegisteredProduction != null)
            {
                foreach (ResourceAmount prod in lastRegisteredProduction)
                {
                    if (prod == null || prod.amount <= 0.001f) continue;
                    float rateDelta = prod.amount * efficiencyDelta;
                    if (rateDelta > 0.001f)
                    {
                        rm.AddProductionRate(prod.type, rateDelta);
                    }
                    else if (rateDelta < -0.001f)
                    {
                        rm.RemoveProductionRate(prod.type, -rateDelta);
                    }
                }
            }

            if (lastRegisteredConsumption != null)
            {
                foreach (ResourceAmount cons in lastRegisteredConsumption)
                {
                    if (cons == null || cons.amount <= 0.001f) continue;
                    float rateDelta = cons.amount * efficiencyDelta;
                    if (rateDelta > 0.001f)
                    {
                        rm.AddConsumptionRate(cons.type, rateDelta);
                    }
                    else if (rateDelta < -0.001f)
                    {
                        rm.RemoveConsumptionRate(cons.type, -rateDelta);
                    }
                }
            }

            if (lastRegisteredEnergyProduction > 0.001f)
            {
                float rateDelta = lastRegisteredEnergyProduction * efficiencyDelta;
                if (rateDelta > 0.001f)
                {
                    rm.AddProductionRate(ResourceType.Energy, rateDelta);
                }
                else if (rateDelta < -0.001f)
                {
                    rm.RemoveProductionRate(ResourceType.Energy, -rateDelta);
                }
            }

            if (lastRegisteredEnergyConsumption > 0.001f)
            {
                float rateDelta = lastRegisteredEnergyConsumption * efficiencyDelta;
                if (rateDelta > 0.001f)
                {
                    rm.AddConsumptionRate(ResourceType.Energy, rateDelta);
                }
                else if (rateDelta < -0.001f)
                {
                    rm.RemoveConsumptionRate(ResourceType.Energy, -rateDelta);
                }
            }

            lastRegisteredEfficiency = newEfficiency;
        }

        private void ProcessProduction(float deltaTime)
        {
            if (ResourceManager.Instance == null || data == null) return;
            if (deltaTime <= 0f) return;

            ResourceAmount[] consumptions = GetCachedConsumption();
            bool canConsume = true;

            foreach (ResourceAmount cons in consumptions)
            {
                if (cons == null || cons.amount <= 0.001f) continue;
                float amount = cons.amount * deltaTime;
                if (!ResourceManager.Instance.HasResource(cons.type, amount))
                {
                    canConsume = false;
                    break;
                }
            }

            if (!canConsume)
            {
                productionEfficiency *= 0.9f;
                return;
            }

            foreach (ResourceAmount cons in consumptions)
            {
                if (cons == null || cons.amount <= 0.001f) continue;
                ResourceManager.Instance.SpendResource(cons.type, cons.amount * deltaTime);
            }

            ResourceAmount[] productions = GetCachedProduction();
            foreach (ResourceAmount prod in productions)
            {
                if (prod == null || prod.amount <= 0.001f) continue;
                ResourceManager.Instance.AddResource(prod.type, prod.amount * deltaTime);
            }

            float energyProd = GetCachedEnergyProduction();
            if (energyProd > 0.001f)
            {
                ResourceManager.Instance.AddResource(ResourceType.Energy, energyProd * deltaTime);
            }

            float energyCons = GetCachedEnergyConsumption();
            if (energyCons > 0.001f)
            {
                ResourceManager.Instance.SpendResource(ResourceType.Energy, energyCons * deltaTime);
            }
        }

        public void Initialize(BuildingData buildingData, Vector2Int position, int rot = 0)
        {
            if (buildingData == null)
            {
                Debug.LogError("Building.Initialize: buildingData is null!");
                return;
            }

            data = buildingData;
            gridPosition = position;
            rotation = rot;
            currentLevel = 1;
            state = BuildingState.Constructing;
            constructionProgress = 0f;
            isUpgrading = false;
            upgradingToLevel = 0;
            effectsApplied = false;
            productionPaused = false;
            productionEfficiency = 0f;
            cacheDirty = true;

            EnsureCollider();
        }

        private void EnsureCollider()
        {
            if (hasCollider) return;

            BoxCollider collider = GetComponent<BoxCollider>();
            if (collider == null)
            {
                collider = gameObject.AddComponent<BoxCollider>();
            }

            if (data != null)
            {
                float cellSize = BuildingGrid.Instance != null ? BuildingGrid.Instance.cellSize : 2f;
                Vector2Int size = BuildingGrid.Instance != null ?
                    BuildingGrid.Instance.GetBuildingSize(this) : data.size;
                collider.size = new Vector3(size.x * cellSize, 3f, size.y * cellSize);
                collider.center = new Vector3(size.x * cellSize * 0.5f, 1.5f, size.y * cellSize * 0.5f);
            }
            else
            {
                collider.size = new Vector3(2f, 3f, 2f);
                collider.center = new Vector3(1f, 1.5f, 1f);
            }

            hasCollider = true;
        }

        public float GetBuildTime()
        {
            float time = data != null ? data.buildTime : 10f;
            if (DifficultyManager.Instance != null)
            {
                time *= DifficultyManager.Instance.BuildTimeMultiplier;
            }
            return time;
        }

        public float GetCurrentBuildTime()
        {
            if (isUpgrading)
            {
                return GetUpgradeTime(upgradingToLevel);
            }
            return GetBuildTime();
        }

        public float GetUpgradeTime(int targetLevel)
        {
            if (data == null) return 10f;
            if (targetLevel <= currentLevel || targetLevel > data.maxLevel)
                return 0f;

            BuildingUpgrade upgrade = null;
            if (data.upgrades != null)
            {
                upgrade = data.upgrades.Find(u => u != null && u.level == targetLevel);
            }
            float time = upgrade != null ? upgrade.buildTime : data.buildTime;

            if (DifficultyManager.Instance != null)
            {
                time *= DifficultyManager.Instance.BuildTimeMultiplier;
            }
            return time;
        }

        public bool CanUpgrade()
        {
            if (data == null) return false;
            if (state != BuildingState.Active) return false;
            if (isUpgrading) return false;
            return currentLevel < data.maxLevel;
        }

        public bool StartUpgrade()
        {
            if (!CanUpgrade()) return false;
            if (ResourceManager.Instance == null) return false;

            int nextLevel = currentLevel + 1;
            BuildingUpgrade upgrade = null;
            if (data.upgrades != null)
            {
                upgrade = data.upgrades.Find(u => u != null && u.level == nextLevel);
            }

            if (upgrade == null) return false;
            if (!ResourceManager.Instance.HasResources(upgrade.cost)) return false;
            if (!ResourceManager.Instance.SpendResources(upgrade.cost))
                return false;

            isUpgrading = true;
            upgradingToLevel = nextLevel;
            SetState(BuildingState.Constructing);
            constructionProgress = 0f;

            return true;
        }

        private void CompleteUpgrade()
        {
            if (!isUpgrading || upgradingToLevel <= currentLevel)
            {
                isUpgrading = false;
                upgradingToLevel = 0;
                SetState(BuildingState.Active);
                return;
            }

            currentLevel = upgradingToLevel;
            isUpgrading = false;
            upgradingToLevel = 0;
            cacheDirty = true;

            ReapplyBuildingEffects();
            SetState(BuildingState.Active);
            OnBuildingLevelUp?.Invoke(this);
        }

        public void SetState(BuildingState newState)
        {
            if (state == newState) return;

            BuildingState oldState = state;
            state = newState;

            if (oldState == BuildingState.Active && newState != BuildingState.Active)
            {
                RemoveBuildingEffects();
            }
            else if (oldState != BuildingState.Active && newState == BuildingState.Active)
            {
                ApplyBuildingEffects();
            }

            OnBuildingStateChanged?.Invoke(this);
        }

        private void ApplyBuildingEffects()
        {
            if (effectsApplied)
            {
                Debug.LogWarning($"Building effects already applied for {data?.displayName}");
                return;
            }

            ResourceManager resourceManager = ResourceManager.Instance;
            if (resourceManager == null || data == null) return;

            ResourceAmount[] prods = GetCachedProduction();
            ResourceAmount[] cons = GetCachedConsumption();
            float energyProd = GetCachedEnergyProduction();
            float energyCons = GetCachedEnergyConsumption();

            float initialEfficiency = 0f;

            foreach (ResourceAmount prod in prods)
            {
                if (prod == null || prod.amount <= 0.001f) continue;
                float rate = prod.amount * initialEfficiency;
                if (rate > 0.001f)
                {
                    resourceManager.AddProductionRate(prod.type, rate);
                }
            }

            foreach (ResourceAmount consItem in cons)
            {
                if (consItem == null || consItem.amount <= 0.001f) continue;
                float rate = consItem.amount * initialEfficiency;
                if (rate > 0.001f)
                {
                    resourceManager.AddConsumptionRate(consItem.type, rate);
                }
            }

            if (energyProd > 0.001f)
            {
                float rate = energyProd * initialEfficiency;
                if (rate > 0.001f)
                {
                    resourceManager.AddProductionRate(ResourceType.Energy, rate);
                }
            }

            if (energyCons > 0.001f)
            {
                float rate = energyCons * initialEfficiency;
                if (rate > 0.001f)
                {
                    resourceManager.AddConsumptionRate(ResourceType.Energy, rate);
                }
            }

            foreach (ResourceAmount storage in GetStorageBonus())
            {
                if (storage == null) continue;
                resourceManager.IncreaseCap(storage.type, storage.amount);
            }

            lastRegisteredProduction = prods;
            lastRegisteredConsumption = cons;
            lastRegisteredEnergyProduction = energyProd;
            lastRegisteredEnergyConsumption = energyCons;
            lastRegisteredEfficiency = initialEfficiency;

            effectsApplied = true;
        }

        private void RemoveBuildingEffects()
        {
            if (!effectsApplied) return;

            ResourceManager resourceManager = ResourceManager.Instance;
            if (resourceManager == null || data == null)
            {
                effectsApplied = false;
                return;
            }

            float eff = lastRegisteredEfficiency;

            if (lastRegisteredProduction != null)
            {
                foreach (ResourceAmount prod in lastRegisteredProduction)
                {
                    if (prod == null || prod.amount <= 0.001f) continue;
                    float rate = prod.amount * eff;
                    if (rate > 0.001f)
                    {
                        resourceManager.RemoveProductionRate(prod.type, rate);
                    }
                }
            }

            if (lastRegisteredConsumption != null)
            {
                foreach (ResourceAmount cons in lastRegisteredConsumption)
                {
                    if (cons == null || cons.amount <= 0.001f) continue;
                    float rate = cons.amount * eff;
                    if (rate > 0.001f)
                    {
                        resourceManager.RemoveConsumptionRate(cons.type, rate);
                    }
                }
            }

            if (lastRegisteredEnergyProduction > 0.001f)
            {
                float rate = lastRegisteredEnergyProduction * eff;
                if (rate > 0.001f)
                {
                    resourceManager.RemoveProductionRate(ResourceType.Energy, rate);
                }
            }

            if (lastRegisteredEnergyConsumption > 0.001f)
            {
                float rate = lastRegisteredEnergyConsumption * eff;
                if (rate > 0.001f)
                {
                    resourceManager.RemoveConsumptionRate(ResourceType.Energy, rate);
                }
            }

            foreach (ResourceAmount storage in GetStorageBonus())
            {
                if (storage == null) continue;
                resourceManager.DecreaseCap(storage.type, storage.amount);
            }

            lastRegisteredProduction = null;
            lastRegisteredConsumption = null;
            lastRegisteredEnergyProduction = 0f;
            lastRegisteredEnergyConsumption = 0f;
            lastRegisteredEfficiency = 0f;

            effectsApplied = false;
            productionEfficiency = 0f;
        }

        private void ReapplyBuildingEffects()
        {
            if (!effectsApplied) return;

            RemoveBuildingEffects();
            cacheDirty = true;
            ApplyBuildingEffects();
        }

        private void UpdateCache()
        {
            if (!cacheDirty) return;
            if (data == null) return;

            List<ResourceAmount> prodList = new List<ResourceAmount>();
            foreach (ResourceAmount baseProd in data.productionPerSecond)
            {
                if (baseProd == null) continue;

                float total = baseProd.amount;
                for (int i = 0; i < currentLevel - 1; i++)
                {
                    if (data.upgrades == null) continue;
                    BuildingUpgrade upgrade = data.upgrades.Find(u => u != null && u.level == i + 2);
                    if (upgrade != null && upgrade.productionBonus != null)
                    {
                        ResourceAmount bonus = upgrade.productionBonus.Find(p => p != null && p.type == baseProd.type);
                        if (bonus != null) total += bonus.amount;
                    }
                }
                prodList.Add(new ResourceAmount { type = baseProd.type, amount = total });
            }
            cachedProduction = prodList.ToArray();

            List<ResourceAmount> consList = new List<ResourceAmount>();
            foreach (ResourceAmount baseCons in data.consumptionPerSecond)
            {
                if (baseCons == null) continue;

                float total = baseCons.amount;
                for (int i = 0; i < currentLevel - 1; i++)
                {
                    if (data.upgrades == null) continue;
                    BuildingUpgrade upgrade = data.upgrades.Find(u => u != null && u.level == i + 2);
                    if (upgrade != null && upgrade.consumptionBonus != null)
                    {
                        ResourceAmount bonus = upgrade.consumptionBonus.Find(c => c != null && c.type == baseCons.type);
                        if (bonus != null) total += bonus.amount;
                    }
                }
                consList.Add(new ResourceAmount { type = baseCons.type, amount = total });
            }
            cachedConsumption = consList.ToArray();

            float eProd = data.energyProduction;
            float eCons = data.energyConsumption;
            for (int i = 0; i < currentLevel - 1; i++)
            {
                if (data.upgrades == null) continue;
                BuildingUpgrade upgrade = data.upgrades.Find(u => u != null && u.level == i + 2);
                if (upgrade != null)
                {
                    eProd += upgrade.energyProductionBonus;
                    eCons += upgrade.energyConsumptionBonus;
                }
            }
            cachedEnergyProduction = Mathf.Max(0f, eProd);
            cachedEnergyConsumption = Mathf.Max(0f, eCons);

            if (DifficultyManager.Instance != null)
            {
                for (int i = 0; i < cachedProduction.Length; i++)
                {
                    if (cachedProduction[i] != null)
                    {
                        cachedProduction[i].amount *= DifficultyManager.Instance.ProductionMultiplier;
                    }
                }

                for (int i = 0; i < cachedConsumption.Length; i++)
                {
                    if (cachedConsumption[i] != null)
                    {
                        cachedConsumption[i].amount *= DifficultyManager.Instance.ConsumptionMultiplier;
                    }
                }

                cachedEnergyProduction *= DifficultyManager.Instance.ProductionMultiplier;
                cachedEnergyConsumption *= DifficultyManager.Instance.ConsumptionMultiplier;
            }

            cacheDirty = false;
        }

        public ResourceAmount[] GetCachedProduction()
        {
            if (cacheDirty) UpdateCache();
            return cachedProduction ?? new ResourceAmount[0];
        }

        public ResourceAmount[] GetCachedConsumption()
        {
            if (cacheDirty) UpdateCache();
            return cachedConsumption ?? new ResourceAmount[0];
        }

        private float GetCachedEnergyProduction()
        {
            if (cacheDirty) UpdateCache();
            return cachedEnergyProduction;
        }

        private float GetCachedEnergyConsumption()
        {
            if (cacheDirty) UpdateCache();
            return cachedEnergyConsumption;
        }

        public List<ResourceAmount> GetProduction()
        {
            List<ResourceAmount> result = new List<ResourceAmount>();
            if (data == null) return result;

            foreach (ResourceAmount baseProd in data.productionPerSecond)
            {
                if (baseProd == null) continue;

                float total = baseProd.amount;
                for (int i = 0; i < currentLevel - 1; i++)
                {
                    if (data.upgrades == null) continue;
                    BuildingUpgrade upgrade = data.upgrades.Find(u => u != null && u.level == i + 2);
                    if (upgrade != null && upgrade.productionBonus != null)
                    {
                        ResourceAmount bonus = upgrade.productionBonus.Find(p => p != null && p.type == baseProd.type);
                        if (bonus != null) total += bonus.amount;
                    }
                }
                result.Add(new ResourceAmount { type = baseProd.type, amount = total });
            }

            return result;
        }

        public List<ResourceAmount> GetConsumption()
        {
            List<ResourceAmount> result = new List<ResourceAmount>();
            if (data == null) return result;

            foreach (ResourceAmount baseCons in data.consumptionPerSecond)
            {
                if (baseCons == null) continue;

                float total = baseCons.amount;
                for (int i = 0; i < currentLevel - 1; i++)
                {
                    if (data.upgrades == null) continue;
                    BuildingUpgrade upgrade = data.upgrades.Find(u => u != null && u.level == i + 2);
                    if (upgrade != null && upgrade.consumptionBonus != null)
                    {
                        ResourceAmount bonus = upgrade.consumptionBonus.Find(c => c != null && c.type == baseCons.type);
                        if (bonus != null) total += bonus.amount;
                    }
                }
                result.Add(new ResourceAmount { type = baseCons.type, amount = total });
            }

            return result;
        }

        public List<ResourceAmount> GetStorageBonus()
        {
            List<ResourceAmount> result = new List<ResourceAmount>();
            if (data == null) return result;

            foreach (ResourceAmount baseStorage in data.storageBonus)
            {
                if (baseStorage == null) continue;

                float total = baseStorage.amount;
                for (int i = 0; i < currentLevel - 1; i++)
                {
                    if (data.upgrades == null) continue;
                    BuildingUpgrade upgrade = data.upgrades.Find(u => u != null && u.level == i + 2);
                    if (upgrade != null && upgrade.storageBonus != null)
                    {
                        ResourceAmount bonus = upgrade.storageBonus.Find(s => s != null && s.type == baseStorage.type);
                        if (bonus != null) total += bonus.amount;
                    }
                }
                result.Add(new ResourceAmount { type = baseStorage.type, amount = total, cap = total });
            }

            return result;
        }

        public float GetEnergyProduction()
        {
            return GetCachedEnergyProduction();
        }

        public float GetEnergyConsumption()
        {
            return GetCachedEnergyConsumption();
        }

        public int GetPopulationCapacity()
        {
            if (data == null) return 0;

            int total = data.populationCapacity;
            for (int i = 0; i < currentLevel - 1; i++)
            {
                if (data.upgrades == null) continue;
                BuildingUpgrade upgrade = data.upgrades.Find(u => u != null && u.level == i + 2);
                if (upgrade != null)
                {
                    total += upgrade.populationBonus;
                }
            }
            return Mathf.Max(0, total);
        }

        public int GetWorkersRequired()
        {
            if (data == null) return 0;

            int total = data.workersRequired;
            for (int i = 0; i < currentLevel - 1; i++)
            {
                if (data.upgrades == null) continue;
                BuildingUpgrade upgrade = data.upgrades.Find(u => u != null && u.level == i + 2);
                if (upgrade != null)
                {
                    total += upgrade.workersBonus;
                }
            }
            return Mathf.Max(0, total);
        }

        public List<ResourceAmount> GetUpgradeCost(int targetLevel)
        {
            List<ResourceAmount> result = new List<ResourceAmount>();

            if (data == null || data.upgrades == null) return result;

            BuildingUpgrade upgrade = data.upgrades.Find(u => u != null && u.level == targetLevel);
            if (upgrade != null && upgrade.cost != null)
            {
                result.AddRange(upgrade.cost);
            }

            return result;
        }

        public void SetProductionPaused(bool paused)
        {
            if (productionPaused == paused) return;
            productionPaused = paused;

            if (effectsApplied)
            {
                if (paused)
                {
                    UpdateProductionRatesForEfficiency(0f);
                    productionEfficiency = 0f;
                }
                else
                {
                    lastRegisteredEfficiency = 0f;
                    productionEfficiency = 0f;
                    cacheDirty = true;
                }
            }

            OnProductionStateChanged?.Invoke(this);
        }

        public void ToggleProduction()
        {
            SetProductionPaused(!productionPaused);
        }

        public void DestroyBuilding()
        {
            RemoveBuildingEffects();
            OnBuildingDestroyed?.Invoke(this);

            OnBuildingStateChanged = null;
            OnBuildingLevelUp = null;
            OnBuildingDestroyed = null;
            OnConstructionComplete = null;
            OnProductionStateChanged = null;

            if (BuildingGrid.Instance != null)
            {
                BuildingGrid.Instance.RemoveBuilding(this);
            }

            Destroy(gameObject);
        }

        public Bounds GetWorldBounds()
        {
            float cellSize = BuildingGrid.Instance != null ? BuildingGrid.Instance.cellSize : 1f;
            Vector3 worldPos = BuildingGrid.Instance != null ?
                BuildingGrid.Instance.GridToWorld(gridPosition) : transform.position;

            Vector2Int size;
            if (data != null)
            {
                size = BuildingGrid.Instance != null ?
                    BuildingGrid.Instance.GetBuildingSize(this) : data.size;
            }
            else
            {
                size = Vector2Int.one;
            }

            Vector3 boundsSize = new Vector3(size.x * cellSize, 3f, size.y * cellSize);
            return new Bounds(worldPos + boundsSize / 2f, boundsSize);
        }

        private void OnDestroy()
        {
            if (effectsApplied)
            {
                RemoveBuildingEffects();
            }

            OnBuildingStateChanged = null;
            OnBuildingLevelUp = null;
            OnBuildingDestroyed = null;
            OnConstructionComplete = null;
            OnProductionStateChanged = null;

            cachedProduction = null;
            cachedConsumption = null;
        }
    }
}
