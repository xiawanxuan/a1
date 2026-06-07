using UnityEngine;
using MarsBase.Resources;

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

        private float constructionProgress = 0f;
        private float productionTimer = 0f;

        public System.Action<Building> OnBuildingStateChanged;
        public System.Action<Building> OnBuildingLevelUp;
        public System.Action<Building> OnBuildingDestroyed;

        public float ConstructionProgress => constructionProgress;
        public bool IsConstructing => state == BuildingState.Constructing;
        public bool IsActive => state == BuildingState.Active;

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
                UpdateProduction();
            }
        }

        private void UpdateConstruction()
        {
            float buildTime = GetBuildTime();
            constructionProgress += Time.deltaTime / buildTime;

            if (constructionProgress >= 1f)
            {
                constructionProgress = 1f;
                SetState(BuildingState.Active);
                OnBuildComplete();
            }
        }

        private void UpdateProduction()
        {
            productionTimer += Time.deltaTime;
            if (productionTimer >= 1f)
            {
                productionTimer -= 1f;
            }
        }

        private void OnBuildComplete()
        {
            ApplyBuildingEffects();
        }

        public void Initialize(BuildingData buildingData, Vector2Int position, int rot = 0)
        {
            data = buildingData;
            gridPosition = position;
            rotation = rot;
            currentLevel = 1;
            state = BuildingState.Constructing;
            constructionProgress = 0f;
        }

        public float GetBuildTime()
        {
            return data.buildTime;
        }

        public float GetUpgradeTime(int targetLevel)
        {
            if (targetLevel <= currentLevel || targetLevel > data.maxLevel)
                return 0f;

            BuildingUpgrade upgrade = data.upgrades.Find(u => u.level == targetLevel);
            return upgrade != null ? upgrade.buildTime : data.buildTime;
        }

        public bool CanUpgrade()
        {
            return currentLevel < data.maxLevel;
        }

        public void StartUpgrade()
        {
            if (!CanUpgrade()) return;
            SetState(BuildingState.Constructing);
            constructionProgress = 0f;
        }

        public void CompleteUpgrade()
        {
            currentLevel++;
            SetState(BuildingState.Active);
            OnBuildingLevelUp?.Invoke(this);
            ReapplyBuildingEffects();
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
            ResourceManager resourceManager = ResourceManager.Instance;
            if (resourceManager == null) return;

            foreach (ResourceAmount prod in GetProduction())
            {
                resourceManager.AddProductionRate(prod.type, prod.amount);
            }

            foreach (ResourceAmount cons in GetConsumption())
            {
                resourceManager.AddConsumptionRate(cons.type, cons.amount);
            }

            foreach (ResourceAmount storage in GetStorageBonus())
            {
                resourceManager.IncreaseCap(storage.type, storage.amount);
            }

            if (GetEnergyProduction() > 0)
            {
                resourceManager.AddProductionRate(ResourceType.Energy, GetEnergyProduction());
            }
            if (GetEnergyConsumption() > 0)
            {
                resourceManager.AddConsumptionRate(ResourceType.Energy, GetEnergyConsumption());
            }
        }

        private void RemoveBuildingEffects()
        {
            ResourceManager resourceManager = ResourceManager.Instance;
            if (resourceManager == null) return;

            foreach (ResourceAmount prod in GetProduction())
            {
                resourceManager.RemoveProductionRate(prod.type, prod.amount);
            }

            foreach (ResourceAmount cons in GetConsumption())
            {
                resourceManager.RemoveConsumptionRate(cons.type, cons.amount);
            }

            foreach (ResourceAmount storage in GetStorageBonus())
            {
                resourceManager.DecreaseCap(storage.type, storage.amount);
            }

            if (GetEnergyProduction() > 0)
            {
                resourceManager.RemoveProductionRate(ResourceType.Energy, GetEnergyProduction());
            }
            if (GetEnergyConsumption() > 0)
            {
                resourceManager.RemoveConsumptionRate(ResourceType.Energy, GetEnergyConsumption());
            }
        }

        private void ReapplyBuildingEffects()
        {
            RemoveBuildingEffects();
            ApplyBuildingEffects();
        }

        public System.Collections.Generic.List<ResourceAmount> GetProduction()
        {
            System.Collections.Generic.List<ResourceAmount> result = new System.Collections.Generic.List<ResourceAmount>();

            foreach (ResourceAmount baseProd in data.productionPerSecond)
            {
                float total = baseProd.amount;
                for (int i = 0; i < currentLevel - 1; i++)
                {
                    BuildingUpgrade upgrade = data.upgrades.Find(u => u.level == i + 2);
                    if (upgrade != null)
                    {
                        ResourceAmount bonus = upgrade.productionBonus.Find(p => p.type == baseProd.type);
                        if (bonus != null) total += bonus.amount;
                    }
                }
                result.Add(new ResourceAmount { type = baseProd.type, amount = total });
            }

            return result;
        }

        public System.Collections.Generic.List<ResourceAmount> GetConsumption()
        {
            System.Collections.Generic.List<ResourceAmount> result = new System.Collections.Generic.List<ResourceAmount>();

            foreach (ResourceAmount baseCons in data.consumptionPerSecond)
            {
                float total = baseCons.amount;
                for (int i = 0; i < currentLevel - 1; i++)
                {
                    BuildingUpgrade upgrade = data.upgrades.Find(u => u.level == i + 2);
                    if (upgrade != null)
                    {
                        ResourceAmount bonus = upgrade.consumptionBonus.Find(c => c.type == baseCons.type);
                        if (bonus != null) total += bonus.amount;
                    }
                }
                result.Add(new ResourceAmount { type = baseCons.type, amount = total });
            }

            return result;
        }

        public System.Collections.Generic.List<ResourceAmount> GetStorageBonus()
        {
            System.Collections.Generic.List<ResourceAmount> result = new System.Collections.Generic.List<ResourceAmount>();

            foreach (ResourceAmount baseStorage in data.storageBonus)
            {
                float total = baseStorage.amount;
                for (int i = 0; i < currentLevel - 1; i++)
                {
                    BuildingUpgrade upgrade = data.upgrades.Find(u => u.level == i + 2);
                    if (upgrade != null)
                    {
                        ResourceAmount bonus = upgrade.storageBonus.Find(s => s.type == baseStorage.type);
                        if (bonus != null) total += bonus.amount;
                    }
                }
                result.Add(new ResourceAmount { type = baseStorage.type, amount = total, cap = total });
            }

            return result;
        }

        public float GetEnergyProduction()
        {
            float total = data.energyProduction;
            for (int i = 0; i < currentLevel - 1; i++)
            {
                BuildingUpgrade upgrade = data.upgrades.Find(u => u.level == i + 2);
                if (upgrade != null)
                {
                    total += upgrade.energyProductionBonus;
                }
            }
            return total;
        }

        public float GetEnergyConsumption()
        {
            float total = data.energyConsumption;
            for (int i = 0; i < currentLevel - 1; i++)
            {
                BuildingUpgrade upgrade = data.upgrades.Find(u => u.level == i + 2);
                if (upgrade != null)
                {
                    total += upgrade.energyConsumptionBonus;
                }
            }
            return total;
        }

        public int GetPopulationCapacity()
        {
            int total = data.populationCapacity;
            for (int i = 0; i < currentLevel - 1; i++)
            {
                BuildingUpgrade upgrade = data.upgrades.Find(u => u.level == i + 2);
                if (upgrade != null)
                {
                    total += upgrade.populationBonus;
                }
            }
            return total;
        }

        public int GetWorkersRequired()
        {
            int total = data.workersRequired;
            for (int i = 0; i < currentLevel - 1; i++)
            {
                BuildingUpgrade upgrade = data.upgrades.Find(u => u.level == i + 2);
                if (upgrade != null)
                {
                    total += upgrade.workersBonus;
                }
            }
            return total;
        }

        public void DestroyBuilding()
        {
            RemoveBuildingEffects();
            OnBuildingDestroyed?.Invoke(this);
            Destroy(gameObject);
        }

        public Bounds GetWorldBounds()
        {
            float cellSize = BuildingGrid.Instance != null ? BuildingGrid.Instance.cellSize : 1f;
            Vector3 worldPos = BuildingGrid.Instance != null ?
                BuildingGrid.Instance.GridToWorld(gridPosition) : transform.position;

            Vector3 size = new Vector3(data.size.x * cellSize, 2f, data.size.y * cellSize);
            return new Bounds(worldPos + size / 2f, size);
        }
    }
}
