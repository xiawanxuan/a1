using System.Collections.Generic;
using UnityEngine;
using MarsBase.Resources;

namespace MarsBase.Buildings
{
    public enum BuildingType
    {
        Habitat,
        SolarPanel,
        MiningDrill,
        Smelter,
        WaterExtractor,
        OxygenGenerator,
        Greenhouse,
        ResearchLab,
        StorageUnit,
        Factory,
        GlassForge,
        ElectronicsLab
    }

    public enum BuildingState
    {
        Placing,
        Constructing,
        Active,
        Disabled,
        Damaged
    }

    [CreateAssetMenu(fileName = "NewBuilding", menuName = "Mars Base/Building Data")]
    public class BuildingData : ScriptableObject
    {
        [Header("基础信息")]
        public BuildingType type;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        public GameObject prefab;

        [Header("尺寸")]
        public Vector2Int size = Vector2Int.one;

        [Header("建造")]
        public List<ResourceAmount> buildCost = new List<ResourceAmount>();
        public float buildTime = 10f;

        [Header("升级")]
        public int maxLevel = 1;
        public List<BuildingUpgrade> upgrades = new List<BuildingUpgrade>();

        [Header("生产/消耗")]
        public List<ResourceAmount> productionPerSecond = new List<ResourceAmount>();
        public List<ResourceAmount> consumptionPerSecond = new List<ResourceAmount>();

        [Header("存储加成")]
        public List<ResourceAmount> storageBonus = new List<ResourceAmount>();

        [Header("人口")]
        public int populationCapacity;
        public int workersRequired;

        [Header("能源")]
        public float energyConsumption;
        public float energyProduction;

        [Header("地形要求")]
        public bool requiresFlatGround = true;
        public bool requiresNearResource = false;
        public ResourceType requiredResourceType;
        public float minResourceRichness = 0.3f;
    }

    [System.Serializable]
    public class BuildingUpgrade
    {
        public int level;
        public string displayName;
        public List<ResourceAmount> cost = new List<ResourceAmount>();
        public float buildTime = 10f;
        public List<ResourceAmount> productionBonus = new List<ResourceAmount>();
        public List<ResourceAmount> consumptionBonus = new List<ResourceAmount>();
        public List<ResourceAmount> storageBonus = new List<ResourceAmount>();
        public int populationBonus;
        public int workersBonus;
        public float energyProductionBonus;
        public float energyConsumptionBonus;
    }
}
