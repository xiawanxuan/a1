using System.Collections.Generic;
using UnityEngine;
using MarsBase.Resources;

namespace MarsBase.Buildings
{
    public class BuildingManager : MonoBehaviour
    {
        public static BuildingManager Instance { get; private set; }

        [Header("建筑数据")]
        public List<BuildingData> allBuildingData = new List<BuildingData>();

        [Header("父物体")]
        public Transform buildingsParent;

        [Header("建造模式")]
        public GameObject placementGhostPrefab;

        private BuildingData placingBuildingData;
        private GameObject placementGhost;
        private int placementRotation = 0;
        private bool isInBuildMode = false;

        private Material validGhostMaterial;
        private Material invalidGhostMaterial;
        private bool materialsInitialized = false;

        private List<Building> buildingsCache = new List<Building>();
        private bool cacheDirty = true;

        public System.Action<Building> OnBuildingCreated;
        public System.Action<Building> OnBuildingRemoved;
        public System.Action<bool> OnBuildModeChanged;

        public bool IsInBuildMode => isInBuildMode;
        public BuildingData PlacingBuildingData => placingBuildingData;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeMaterials();
        }

        private void OnDestroy()
        {
            CleanupGhostMaterials();

            if (placementGhost != null)
            {
                Destroy(placementGhost);
                placementGhost = null;
            }

            OnBuildingCreated = null;
            OnBuildingRemoved = null;
            OnBuildModeChanged = null;

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeMaterials()
        {
            if (materialsInitialized) return;

            Shader standardShader = Shader.Find("Standard");
            if (standardShader == null)
            {
                standardShader = Shader.Find("Diffuse");
            }

            validGhostMaterial = new Material(standardShader);
            validGhostMaterial.color = new Color(0f, 1f, 0f, 0.5f);
            SetupTransparentMaterial(validGhostMaterial);

            invalidGhostMaterial = new Material(standardShader);
            invalidGhostMaterial.color = new Color(1f, 0f, 0f, 0.5f);
            SetupTransparentMaterial(invalidGhostMaterial);

            materialsInitialized = true;
        }

        private void SetupTransparentMaterial(Material mat)
        {
            if (mat == null) return;

            mat.SetFloat("_Mode", 3);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
        }

        private void CleanupGhostMaterials()
        {
            if (validGhostMaterial != null)
            {
                Destroy(validGhostMaterial);
                validGhostMaterial = null;
            }
            if (invalidGhostMaterial != null)
            {
                Destroy(invalidGhostMaterial);
                invalidGhostMaterial = null;
            }
            materialsInitialized = false;
        }

        public BuildingData GetBuildingData(BuildingType type)
        {
            if (allBuildingData == null) return null;
            return allBuildingData.Find(b => b != null && b.type == type);
        }

        public List<Building> GetAllBuildings()
        {
            if (BuildingGrid.Instance == null) return new List<Building>();
            return BuildingGrid.Instance.GetAllBuildings();
        }

        public int GetBuildingCount(BuildingType type)
        {
            int count = 0;
            List<Building> buildings = GetAllBuildings();
            foreach (Building b in buildings)
            {
                if (b != null && b.data != null && b.data.type == type && b.IsActive)
                    count++;
            }
            return count;
        }

        public void StartBuildMode(BuildingType buildingType)
        {
            BuildingData data = GetBuildingData(buildingType);
            if (data == null)
            {
                Debug.LogWarning($"Building type {buildingType} not found!");
                return;
            }

            CancelBuildMode();

            placingBuildingData = data;
            placementRotation = 0;
            isInBuildMode = true;

            CreatePlacementGhost();
            OnBuildModeChanged?.Invoke(true);
        }

        public void CancelBuildMode()
        {
            if (!isInBuildMode) return;

            isInBuildMode = false;
            placingBuildingData = null;

            if (placementGhost != null)
            {
                Destroy(placementGhost);
                placementGhost = null;
            }

            OnBuildModeChanged?.Invoke(false);
        }

        private void CreatePlacementGhost()
        {
            if (placementGhost != null)
            {
                Destroy(placementGhost);
                placementGhost = null;
            }

            if (placingBuildingData == null) return;

            if (placingBuildingData.prefab != null)
            {
                placementGhost = Instantiate(placingBuildingData.prefab);
            }
            else if (placementGhostPrefab != null)
            {
                placementGhost = Instantiate(placementGhostPrefab);
            }
            else
            {
                placementGhost = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Collider collider = placementGhost.GetComponent<Collider>();
                if (collider != null)
                {
                    Destroy(collider);
                }
            }

            if (placementGhost != null)
            {
                placementGhost.name = "PlacementGhost";

                Collider[] colliders = placementGhost.GetComponentsInChildren<Collider>();
                foreach (Collider col in colliders)
                {
                    Destroy(col);
                }

                SetGhostMaterial(false);
            }
        }

        private void SetGhostMaterial(bool valid)
        {
            if (placementGhost == null) return;
            if (!materialsInitialized) InitializeMaterials();

            Renderer[] renderers = placementGhost.GetComponentsInChildren<Renderer>();
            Material targetMaterial = valid ? validGhostMaterial : invalidGhostMaterial;

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;
                renderer.sharedMaterial = targetMaterial;
            }
        }

        public void UpdatePlacement(Vector3 worldPosition)
        {
            if (!isInBuildMode || BuildingGrid.Instance == null || placementGhost == null)
                return;
            if (placingBuildingData == null) return;

            Vector2Int gridPos = BuildingGrid.Instance.WorldToGrid(worldPosition);
            Vector3 worldPos = BuildingGrid.Instance.GridToWorld(gridPos);

            placementGhost.transform.position = worldPos;
            placementGhost.transform.rotation = Quaternion.Euler(0, placementRotation * 90, 0);

            Vector2Int size = GetRotatedSize(placingBuildingData.size, placementRotation);
            bool canPlace = BuildingGrid.Instance.CanPlaceBuilding(gridPos, size, placingBuildingData.requiresFlatGround)
                           && ResourceManager.Instance != null
                           && ResourceManager.Instance.HasResources(placingBuildingData.buildCost);

            SetGhostMaterial(canPlace);
        }

        public void RotatePlacement()
        {
            placementRotation = (placementRotation + 1) % 4;
        }

        private Vector2Int GetRotatedSize(Vector2Int size, int rotation)
        {
            if (rotation % 2 == 1)
            {
                return new Vector2Int(size.y, size.x);
            }
            return size;
        }

        public bool PlaceBuildingAt(Vector3 worldPosition)
        {
            if (!isInBuildMode || placingBuildingData == null) return false;
            if (BuildingGrid.Instance == null) return false;
            if (ResourceManager.Instance == null) return false;

            Vector2Int gridPos = BuildingGrid.Instance.WorldToGrid(worldPosition);
            Vector2Int size = GetRotatedSize(placingBuildingData.size, placementRotation);

            if (!BuildingGrid.Instance.CanPlaceBuilding(gridPos, size, placingBuildingData.requiresFlatGround))
                return false;

            if (!ResourceManager.Instance.HasResources(placingBuildingData.buildCost))
                return false;

            if (!ResourceManager.Instance.SpendResources(placingBuildingData.buildCost))
                return false;

            GameObject buildingObj = new GameObject(placingBuildingData.displayName);
            if (buildingsParent != null)
                buildingObj.transform.SetParent(buildingsParent);

            Building building = buildingObj.AddComponent<Building>();
            building.Initialize(placingBuildingData, gridPos, placementRotation);

            Vector3 buildPos = BuildingGrid.Instance.GridToWorld(gridPos);
            building.transform.position = buildPos;
            building.transform.rotation = Quaternion.Euler(0, placementRotation * 90, 0);

            building.OnBuildingDestroyed += HandleBuildingDestroyed;

            if (!BuildingGrid.Instance.PlaceBuilding(building, gridPos))
            {
                building.OnBuildingDestroyed -= HandleBuildingDestroyed;
                Destroy(buildingObj);
                return false;
            }

            cacheDirty = true;
            OnBuildingCreated?.Invoke(building);

            return true;
        }

        private void HandleBuildingDestroyed(Building building)
        {
            if (building != null)
            {
                building.OnBuildingDestroyed -= HandleBuildingDestroyed;
            }
            cacheDirty = true;
            OnBuildingRemoved?.Invoke(building);
        }

        public void DemolishBuilding(Building building)
        {
            if (building == null) return;
            if (building.data == null) return;

            if (ResourceManager.Instance != null && building.data.buildCost != null)
            {
                foreach (ResourceAmount cost in building.data.buildCost)
                {
                    if (cost == null) continue;
                    ResourceManager.Instance.AddResource(cost.type, cost.amount * 0.5f);
                }
            }

            building.DestroyBuilding();
            cacheDirty = true;
        }

        public bool UpgradeBuilding(Building building)
        {
            if (building == null) return false;
            return building.StartUpgrade();
        }

        public List<BuildingType> GetAvailableBuildingTypes()
        {
            List<BuildingType> types = new List<BuildingType>();
            if (allBuildingData == null) return types;

            foreach (BuildingData data in allBuildingData)
            {
                if (data != null)
                {
                    types.Add(data.type);
                }
            }
            return types;
        }

        public void ClearAllBuildings()
        {
            List<Building> buildings = GetAllBuildings();
            foreach (Building building in buildings)
            {
                if (building != null)
                {
                    building.OnBuildingDestroyed -= HandleBuildingDestroyed;
                    Destroy(building.gameObject);
                }
            }

            if (BuildingGrid.Instance != null)
            {
                for (int x = 0; x < BuildingGrid.Instance.width; x++)
                {
                    for (int z = 0; z < BuildingGrid.Instance.height; z++)
                    {
                    }
                }
            }

            cacheDirty = true;
        }
    }
}
