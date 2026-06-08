using UnityEngine;
using MarsBase.Core;
using MarsBase.Resources;
using MarsBase.Buildings;
using MarsBase.Terrain;
using MarsBase.Camera;
using MarsBase.Input;
using MarsBase.Survival;
using MarsBase.UI;
using System.Collections.Generic;

namespace MarsBase.Core
{
    public class GameBootstrap : MonoBehaviour
    {
        [Header("引用")]
        public TerrainGenerator terrainGenerator;
        public BuildingGrid buildingGrid;
        public BuildingManager buildingManager;
        public ResourceManager resourceManager;
        public SurvivalManager survivalManager;
        public GameManager gameManager;
        public CameraController cameraController;
        public PlayerInput playerInput;

        [Header("初始建筑")]
        public List<StartingBuilding> startingBuildings = new List<StartingBuilding>();

        [Header("初始资源")]
        public List<ResourceAmount> startingResources = new List<ResourceAmount>();

        [Header("建筑数据")]
        public List<BuildingData> allBuildings = new List<BuildingData>();

        private bool isInitialized = false;

        private void Awake()
        {
            if (!isInitialized)
            {
                InitializeGame();
            }
        }

        private void Start()
        {
            if (isInitialized)
            {
                StartGame();
            }
        }

        private void InitializeGame()
        {
            isInitialized = true;

            CreateManagers();
            ConfigureBuildingData();
            ConfigureStartingResources();
        }

        private void CreateManagers()
        {
            if (GameManager.Instance == null && gameManager == null)
            {
                GameObject gmObj = new GameObject("GameManager");
                gameManager = gmObj.AddComponent<GameManager>();
            }

            if (ResourceManager.Instance == null && resourceManager == null)
            {
                GameObject rmObj = new GameObject("ResourceManager");
                resourceManager = rmObj.AddComponent<ResourceManager>();
            }

            if (BuildingManager.Instance == null && buildingManager == null)
            {
                GameObject bmObj = new GameObject("BuildingManager");
                buildingManager = bmObj.AddComponent<BuildingManager>();
            }

            if (SurvivalManager.Instance == null && survivalManager == null)
            {
                GameObject smObj = new GameObject("SurvivalManager");
                survivalManager = smObj.AddComponent<SurvivalManager>();
            }
        }

        private void ConfigureBuildingData()
        {
            if (buildingManager != null && allBuildings.Count > 0)
            {
                buildingManager.allBuildingData = allBuildings;
            }
            else if (buildingManager != null)
            {
                buildingManager.allBuildingData = CreateDefaultBuildingData();
            }
        }

        private List<BuildingData> CreateDefaultBuildingData()
        {
            List<BuildingData> buildings = new List<BuildingData>();

            BuildingData habitat = ScriptableObject.CreateInstance<BuildingData>();
            habitat.type = BuildingType.Habitat;
            habitat.displayName = "居住舱";
            habitat.description = "为殖民者提供居住空间，增加人口容量。";
            habitat.size = new Vector2Int(2, 2);
            habitat.buildCost = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 20 },
                new ResourceAmount { type = ResourceType.Glass, amount = 10 },
                new ResourceAmount { type = ResourceType.BuildingMaterials, amount = 15 }
            };
            habitat.buildTime = 20f;
            habitat.maxLevel = 3;
            habitat.populationCapacity = 4;
            habitat.energyConsumption = 2f;
            habitat.consumptionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Oxygen, amount = 0.08f },
                new ResourceAmount { type = ResourceType.Water, amount = 0.06f }
            };
            buildings.Add(habitat);

            BuildingData solarPanel = ScriptableObject.CreateInstance<BuildingData>();
            solarPanel.type = BuildingType.SolarPanel;
            solarPanel.displayName = "太阳能板";
            solarPanel.description = "利用太阳能发电，为基地提供能源。";
            solarPanel.size = new Vector2Int(2, 2);
            solarPanel.buildCost = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 10 },
                new ResourceAmount { type = ResourceType.Glass, amount = 15 },
                new ResourceAmount { type = ResourceType.Electronics, amount = 5 }
            };
            solarPanel.buildTime = 15f;
            solarPanel.maxLevel = 3;
            solarPanel.energyProduction = 10f;
            solarPanel.requiresFlatGround = true;
            buildings.Add(solarPanel);

            BuildingData miningDrill = ScriptableObject.CreateInstance<BuildingData>();
            miningDrill.type = BuildingType.MiningDrill;
            miningDrill.displayName = "采矿钻机";
            miningDrill.description = "开采地下矿石资源。需要建在矿脉附近。";
            miningDrill.size = new Vector2Int(2, 2);
            miningDrill.buildCost = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 30 },
                new ResourceAmount { type = ResourceType.Electronics, amount = 10 }
            };
            miningDrill.buildTime = 25f;
            miningDrill.maxLevel = 3;
            miningDrill.energyConsumption = 5f;
            miningDrill.workersRequired = 2;
            miningDrill.productionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronOre, amount = 0.5f }
            };
            miningDrill.requiresFlatGround = true;
            buildings.Add(miningDrill);

            BuildingData smelter = ScriptableObject.CreateInstance<BuildingData>();
            smelter.type = BuildingType.Smelter;
            smelter.displayName = "冶炼厂";
            smelter.description = "将矿石冶炼成金属锭。";
            smelter.size = new Vector2Int(3, 3);
            smelter.buildCost = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 40 },
                new ResourceAmount { type = ResourceType.BuildingMaterials, amount = 20 }
            };
            smelter.buildTime = 30f;
            smelter.maxLevel = 3;
            smelter.energyConsumption = 8f;
            smelter.workersRequired = 3;
            smelter.productionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 0.2f }
            };
            smelter.consumptionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronOre, amount = 0.4f }
            };
            buildings.Add(smelter);

            BuildingData waterExtractor = ScriptableObject.CreateInstance<BuildingData>();
            waterExtractor.type = BuildingType.WaterExtractor;
            waterExtractor.displayName = "水提取器";
            waterExtractor.description = "从冰层或大气中提取水资源。";
            waterExtractor.size = new Vector2Int(2, 2);
            waterExtractor.buildCost = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 25 },
                new ResourceAmount { type = ResourceType.Electronics, amount = 8 }
            };
            waterExtractor.buildTime = 20f;
            waterExtractor.maxLevel = 3;
            waterExtractor.energyConsumption = 4f;
            waterExtractor.workersRequired = 1;
            waterExtractor.productionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Water, amount = 0.3f }
            };
            buildings.Add(waterExtractor);

            BuildingData oxygenGenerator = ScriptableObject.CreateInstance<BuildingData>();
            oxygenGenerator.type = BuildingType.OxygenGenerator;
            oxygenGenerator.displayName = "制氧机";
            oxygenGenerator.description = "电解水产生氧气，维持基地呼吸。";
            oxygenGenerator.size = new Vector2Int(2, 2);
            oxygenGenerator.buildCost = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 20 },
                new ResourceAmount { type = ResourceType.Glass, amount = 10 },
                new ResourceAmount { type = ResourceType.Electronics, amount = 12 }
            };
            oxygenGenerator.buildTime = 20f;
            oxygenGenerator.maxLevel = 3;
            oxygenGenerator.energyConsumption = 6f;
            oxygenGenerator.workersRequired = 1;
            oxygenGenerator.productionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Oxygen, amount = 0.4f }
            };
            oxygenGenerator.consumptionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Water, amount = 0.1f }
            };
            buildings.Add(oxygenGenerator);

            BuildingData greenhouse = ScriptableObject.CreateInstance<BuildingData>();
            greenhouse.type = BuildingType.Greenhouse;
            greenhouse.displayName = "温室";
            greenhouse.description = "种植作物，生产食物。";
            greenhouse.size = new Vector2Int(3, 3);
            greenhouse.buildCost = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 25 },
                new ResourceAmount { type = ResourceType.Glass, amount = 30 },
                new ResourceAmount { type = ResourceType.BuildingMaterials, amount = 15 }
            };
            greenhouse.buildTime = 25f;
            greenhouse.maxLevel = 3;
            greenhouse.energyConsumption = 5f;
            greenhouse.workersRequired = 2;
            greenhouse.productionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Food, amount = 0.25f }
            };
            greenhouse.consumptionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Water, amount = 0.15f }
            };
            buildings.Add(greenhouse);

            BuildingData storageUnit = ScriptableObject.CreateInstance<BuildingData>();
            storageUnit.type = BuildingType.StorageUnit;
            storageUnit.displayName = "存储仓库";
            storageUnit.description = "增加各类资源的存储上限。";
            storageUnit.size = new Vector2Int(2, 2);
            storageUnit.buildCost = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 15 },
                new ResourceAmount { type = ResourceType.BuildingMaterials, amount = 20 }
            };
            storageUnit.buildTime = 15f;
            storageUnit.maxLevel = 3;
            storageUnit.energyConsumption = 1f;
            storageUnit.storageBonus = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronOre, amount = 500 },
                new ResourceAmount { type = ResourceType.CopperOre, amount = 500 },
                new ResourceAmount { type = ResourceType.IronIngot, amount = 300 },
                new ResourceAmount { type = ResourceType.CopperIngot, amount = 300 },
                new ResourceAmount { type = ResourceType.Water, amount = 200 },
                new ResourceAmount { type = ResourceType.Food, amount = 200 }
            };
            buildings.Add(storageUnit);

            BuildingData researchLab = ScriptableObject.CreateInstance<BuildingData>();
            researchLab.type = BuildingType.ResearchLab;
            researchLab.displayName = "研究实验室";
            researchLab.description = "进行科学研究，解锁新技术。";
            researchLab.size = new Vector2Int(3, 3);
            researchLab.buildCost = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 50 },
                new ResourceAmount { type = ResourceType.Glass, amount = 25 },
                new ResourceAmount { type = ResourceType.Electronics, amount = 30 }
            };
            researchLab.buildTime = 40f;
            researchLab.maxLevel = 3;
            researchLab.energyConsumption = 10f;
            researchLab.workersRequired = 3;
            buildings.Add(researchLab);

            BuildingData factory = ScriptableObject.CreateInstance<BuildingData>();
            factory.type = BuildingType.Factory;
            factory.displayName = "工厂";
            factory.description = "生产建筑材料和组件。";
            factory.size = new Vector2Int(4, 4);
            factory.buildCost = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 60 },
                new ResourceAmount { type = ResourceType.BuildingMaterials, amount = 30 },
                new ResourceAmount { type = ResourceType.Electronics, amount = 20 }
            };
            factory.buildTime = 45f;
            factory.maxLevel = 3;
            factory.energyConsumption = 12f;
            factory.workersRequired = 4;
            factory.productionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.BuildingMaterials, amount = 0.3f }
            };
            factory.consumptionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 0.2f },
                new ResourceAmount { type = ResourceType.Silica, amount = 0.1f }
            };
            buildings.Add(factory);

            BuildingData glassForge = ScriptableObject.CreateInstance<BuildingData>();
            glassForge.type = BuildingType.GlassForge;
            glassForge.displayName = "玻璃熔炉";
            glassForge.description = "将硅石熔炼成玻璃。";
            glassForge.size = new Vector2Int(2, 3);
            glassForge.buildCost = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 35 },
                new ResourceAmount { type = ResourceType.BuildingMaterials, amount = 20 }
            };
            glassForge.buildTime = 25f;
            glassForge.maxLevel = 3;
            glassForge.energyConsumption = 7f;
            glassForge.workersRequired = 2;
            glassForge.productionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Glass, amount = 0.25f }
            };
            glassForge.consumptionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Silica, amount = 0.35f }
            };
            buildings.Add(glassForge);

            BuildingData electronicsLab = ScriptableObject.CreateInstance<BuildingData>();
            electronicsLab.type = BuildingType.ElectronicsLab;
            electronicsLab.displayName = "电子实验室";
            electronicsLab.description = "生产高级电子元件。";
            electronicsLab.size = new Vector2Int(3, 2);
            electronicsLab.buildCost = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronIngot, amount = 40 },
                new ResourceAmount { type = ResourceType.CopperIngot, amount = 30 },
                new ResourceAmount { type = ResourceType.Glass, amount = 15 }
            };
            electronicsLab.buildTime = 35f;
            electronicsLab.maxLevel = 3;
            electronicsLab.energyConsumption = 9f;
            electronicsLab.workersRequired = 2;
            electronicsLab.productionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Electronics, amount = 0.15f }
            };
            electronicsLab.consumptionPerSecond = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.CopperIngot, amount = 0.2f },
                new ResourceAmount { type = ResourceType.Silica, amount = 0.1f }
            };
            buildings.Add(electronicsLab);

            return buildings;
        }

        private void ConfigureStartingResources()
        {
            if (resourceManager == null) return;

            if (startingResources.Count == 0)
            {
                startingResources = GetDefaultStartingResources();
            }

            foreach (ResourceAmount res in startingResources)
            {
                resourceManager.AddResource(res.type, res.amount);
            }
        }

        private List<ResourceAmount> GetDefaultStartingResources()
        {
            return new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.IronOre, amount = 100, cap = 500 },
                new ResourceAmount { type = ResourceType.IronIngot, amount = 80, cap = 300 },
                new ResourceAmount { type = ResourceType.CopperOre, amount = 50, cap = 300 },
                new ResourceAmount { type = ResourceType.CopperIngot, amount = 30, cap = 200 },
                new ResourceAmount { type = ResourceType.Silica, amount = 60, cap = 400 },
                new ResourceAmount { type = ResourceType.Glass, amount = 40, cap = 200 },
                new ResourceAmount { type = ResourceType.Water, amount = 150, cap = 500 },
                new ResourceAmount { type = ResourceType.Oxygen, amount = 200, cap = 500 },
                new ResourceAmount { type = ResourceType.Food, amount = 100, cap = 300 },
                new ResourceAmount { type = ResourceType.Energy, amount = 100, cap = 500 },
                new ResourceAmount { type = ResourceType.BuildingMaterials, amount = 50, cap = 300 },
                new ResourceAmount { type = ResourceType.Electronics, amount = 20, cap = 200 },
                new ResourceAmount { type = ResourceType.Credits, amount = 500, cap = 10000 }
            };
        }

        private void StartGame()
        {
            if (terrainGenerator != null)
            {
                terrainGenerator.GenerateTerrain();
            }

            if (buildingGrid != null && terrainGenerator != null)
            {
                buildingGrid.terrain = terrainGenerator;
                buildingGrid.UpdateTerrainData();
            }

            if (cameraController != null && terrainGenerator != null)
            {
                cameraController.SetBounds(Vector2.zero, new Vector2(terrainGenerator.terrainWidth, terrainGenerator.terrainHeight));
            }

            if (survivalManager != null)
            {
                survivalManager.RecalculateMaxPopulation();
            }
        }

        public void RestartGame()
        {
            foreach (Building building in BuildingManager.Instance.GetAllBuildings())
            {
                BuildingGrid.Instance?.RemoveBuilding(building);
                Destroy(building.gameObject);
            }

            if (terrainGenerator != null)
            {
                terrainGenerator.RegenerateWithSeed(Random.Range(0, 99999));
            }

            if (survivalManager != null)
            {
                survivalManager.RestartGame();
            }

            if (gameManager != null)
            {
                gameManager.SetPause(false);
            }
        }
    }

    [System.Serializable]
    public class StartingBuilding
    {
        public BuildingType type;
        public Vector2Int position;
    }
}
