using UnityEngine;
using UnityEngine.EventSystems;
using MarsBase.Core;
using MarsBase.Resources;
using MarsBase.Buildings;
using MarsBase.Terrain;
using MarsBase.Camera;
using MarsBase.Input;
using MarsBase.Survival;
using MarsBase.Environment;
using MarsBase.Settings;
using MarsBase.Trade;
using MarsBase.Diplomacy;

namespace MarsBase.Setup
{
    public class SceneInitializer : MonoBehaviour
    {
        [Header("游戏对象")]
        public GameObject terrainObject;
        public GameObject cameraObject;
        public GameObject lightObject;
        public GameObject uiCanvas;
        public GameObject eventSystem;
        public GameObject buildingsParent;

        [Header("管理器")]
        public GameManager gameManager;
        public ResourceManager resourceManager;
        public BuildingManager buildingManager;
        public BuildingGrid buildingGrid;
        public TerrainGenerator terrainGenerator;
        public CameraController cameraController;
        public PlayerInput playerInput;
        public SurvivalManager survivalManager;
        public DayNightCycle dayNightCycle;
        public DifficultyManager difficultyManager;
        public TradeManager tradeManager;
        public DiplomacyManager diplomacyManager;

        [Header("设置")]
        public bool autoInitialize = true;
        public int mapSeed = 42;

        private void Awake()
        {
            if (autoInitialize)
            {
                InitializeScene();
            }
        }

        public void InitializeScene()
        {
            CreateEssentialObjects();
            SetupManagers();
            SetupTerrain();
            SetupCamera();
            SetupUI();
            SetupLighting();
        }

        private void CreateEssentialObjects()
        {
            if (EventSystem.current == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
                eventSystem = es;
            }

            if (buildingsParent == null)
            {
                buildingsParent = new GameObject("Buildings");
            }
        }

        private void SetupManagers()
        {
            if (GameManager.Instance == null)
            {
                GameObject gmObj = new GameObject("GameManager");
                gameManager = gmObj.AddComponent<GameManager>();
            }
            else
            {
                gameManager = GameManager.Instance;
            }

            if (ResourceManager.Instance == null)
            {
                GameObject rmObj = new GameObject("ResourceManager");
                resourceManager = rmObj.AddComponent<ResourceManager>();
            }
            else
            {
                resourceManager = ResourceManager.Instance;
            }

            if (BuildingManager.Instance == null)
            {
                GameObject bmObj = new GameObject("BuildingManager");
                buildingManager = bmObj.AddComponent<BuildingManager>();
                buildingManager.buildingsParent = buildingsParent.transform;
            }
            else
            {
                buildingManager = BuildingManager.Instance;
            }

            if (BuildingGrid.Instance == null)
            {
                GameObject bgObj = new GameObject("BuildingGrid");
                buildingGrid = bgObj.AddComponent<BuildingGrid>();
            }
            else
            {
                buildingGrid = BuildingGrid.Instance;
            }

            if (SurvivalManager.Instance == null)
            {
                GameObject smObj = new GameObject("SurvivalManager");
                survivalManager = smObj.AddComponent<SurvivalManager>();
            }
            else
            {
                survivalManager = SurvivalManager.Instance;
            }

            if (DifficultyManager.Instance == null)
            {
                GameObject dmObj = new GameObject("DifficultyManager");
                difficultyManager = dmObj.AddComponent<DifficultyManager>();
            }
            else
            {
                difficultyManager = DifficultyManager.Instance;
            }

            if (TradeManager.Instance == null)
            {
                GameObject tmObj = new GameObject("TradeManager");
                tradeManager = tmObj.AddComponent<TradeManager>();
            }
            else
            {
                tradeManager = TradeManager.Instance;
            }

            if (DiplomacyManager.Instance == null)
            {
                GameObject dipObj = new GameObject("DiplomacyManager");
                diplomacyManager = dipObj.AddComponent<DiplomacyManager>();
            }
            else
            {
                diplomacyManager = DiplomacyManager.Instance;
            }
        }

        private void SetupTerrain()
        {
            if (terrainObject == null)
            {
                terrainObject = new GameObject("Terrain");
                terrainGenerator = terrainObject.AddComponent<TerrainGenerator>();
            }
            else
            {
                terrainGenerator = terrainObject.GetComponent<TerrainGenerator>();
                if (terrainGenerator == null)
                {
                    terrainGenerator = terrainObject.AddComponent<TerrainGenerator>();
                }
            }

            terrainGenerator.heightNoise.seed = mapSeed;
            terrainGenerator.detailNoise.seed = mapSeed + 100;
            terrainGenerator.resourceNoise.seed = mapSeed + 200;

            if (buildingGrid != null)
            {
                buildingGrid.terrain = terrainGenerator;
            }
        }

        private void SetupCamera()
        {
            if (cameraObject == null)
            {
                cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                Camera cam = cameraObject.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.5f, 0.3f, 0.2f);
                cam.fieldOfView = 60f;
                cam.farClipPlane = 1000f;

                cameraObject.AddComponent<AudioListener>();
                cameraObject.AddComponent<FlareLayer>();
            }

            if (CameraController.Instance == null)
            {
                cameraController = cameraObject.AddComponent<CameraController>();
            }
            else
            {
                cameraController = CameraController.Instance;
            }

            if (PlayerInput.Instance == null)
            {
                GameObject piObj = new GameObject("PlayerInput");
                playerInput = piObj.AddComponent<PlayerInput>();
                playerInput.mainCamera = cameraObject.GetComponent<Camera>();
                playerInput.terrain = terrainGenerator;
            }
            else
            {
                playerInput = PlayerInput.Instance;
            }
        }

        private void SetupUI()
        {
            if (uiCanvas == null)
            {
                uiCanvas = new GameObject("UICanvas");
                Canvas canvas = uiCanvas.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10;

                CanvasScaler scaler = uiCanvas.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;

                GraphicRaycaster raycaster = uiCanvas.AddComponent<GraphicRaycaster>();
            }
        }

        private void SetupLighting()
        {
            if (lightObject == null)
            {
                lightObject = new GameObject("Directional Light");
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(1f, 0.9f, 0.7f);
                light.intensity = 1.5f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.7f;

                lightObject.transform.rotation = Quaternion.Euler(45, 45, 0);

                RenderSettings.sun = light;
            }

            if (dayNightCycle == null)
            {
                dayNightCycle = lightObject.AddComponent<DayNightCycle>();
                dayNightCycle.sunLight = lightObject.GetComponent<Light>();
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.4f, 0.25f, 0.15f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.9f, 0.6f, 0.4f, 0.5f);
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.008f;
        }

        public void RegenerateTerrain(int seed)
        {
            mapSeed = seed;
            if (terrainGenerator != null)
            {
                terrainGenerator.RegenerateWithSeed(seed);
            }

            if (buildingGrid != null)
            {
                buildingGrid.UpdateTerrainData();
            }
        }
    }
}
