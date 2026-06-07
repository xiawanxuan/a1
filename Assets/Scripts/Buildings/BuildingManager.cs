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

        private Building currentBuilding;
        private BuildingData placingBuildingData;
        private GameObject placementGhost;
        private int placementRotation = 0;
        private bool isInBuildMode = false;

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
        }

        public BuildingData GetBuildingData(BuildingType type)
        {
            return allBuildingData.Find(b => b.type == type);
        }

        public List<Building> GetAllBuildings()
        {
            return BuildingGrid.Instance != null ? BuildingGrid.Instance.GetAllBuildings() : new List<Building>();
        }

        public int GetBuildingCount(BuildingType type)
        {
            int count = 0;
            foreach (Building b in GetAllBuildings())
            {
                if (b.data.type == type && b.IsActive) count++;
            }
            return count;
        }

        public void StartBuildMode(BuildingType buildingType)
        {
            BuildingData data = GetBuildingData(buildingType);
            if (data == null) return;

            placingBuildingData = data;
            placementRotation = 0;
            isInBuildMode = true;

            CreatePlacementGhost();
            OnBuildModeChanged?.Invoke(true);
        }

        public void CancelBuildMode()
        {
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
            }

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
            }

            SetGhostMaterial(placementGhost, false);
        }

        private void SetGhostMaterial(GameObject ghost, bool valid)
        {
            Renderer[] renderers = ghost.GetComponentsInChildren<Renderer>();
            Color color = valid ? Color.green * 0.7f : Color.red * 0.7f;

            foreach (Renderer renderer in renderers)
            {
                Material mat = new Material(renderer.material);
                mat.color = color;
                mat.SetFloat("_Mode", 3);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = 3000;
                mat.color = color;
                renderer.material = mat;
            }
        }

        public void UpdatePlacement(Vector3 worldPosition)
        {
            if (!isInBuildMode || BuildingGrid.Instance == null) return;

            Vector2Int gridPos = BuildingGrid.Instance.WorldToGrid(worldPosition);
            Vector3 worldPos = BuildingGrid.Instance.GridToWorld(gridPos);

            if (placementGhost != null)
            {
                placementGhost.transform.position = worldPos;
                placementGhost.transform.rotation = Quaternion.Euler(0, placementRotation * 90, 0);

                Vector2Int size = GetRotatedSize(placingBuildingData.size, placementRotation);
                bool canPlace = BuildingGrid.Instance.CanPlaceBuilding(gridPos, size, placingBuildingData.requiresFlatGround);
                SetGhostMaterial(placementGhost, canPlace);
            }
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

            Vector2Int gridPos = BuildingGrid.Instance.WorldToGrid(worldPosition);
            Vector2Int size = GetRotatedSize(placingBuildingData.size, placementRotation);

            if (!BuildingGrid.Instance.CanPlaceBuilding(gridPos, size, placingBuildingData.requiresFlatGround))
                return false;

            if (!ResourceManager.Instance.HasResources(placingBuildingData.buildCost))
                return false;

            ResourceManager.Instance.SpendResources(placingBuildingData.buildCost);

            GameObject buildingObj = new GameObject(placingBuildingData.displayName);
            if (buildingsParent != null)
                buildingObj.transform.SetParent(buildingsParent);

            Building building = buildingObj.AddComponent<Building>();
            building.Initialize(placingBuildingData, gridPos, placementRotation);

            Vector3 buildPos = BuildingGrid.Instance.GridToWorld(gridPos);
            building.transform.position = buildPos;
            building.transform.rotation = Quaternion.Euler(0, placementRotation * 90, 0);

            BuildingGrid.Instance.PlaceBuilding(building, gridPos);

            OnBuildingCreated?.Invoke(building);

            return true;
        }

        public void DemolishBuilding(Building building)
        {
            if (building == null) return;

            foreach (ResourceAmount cost in building.data.buildCost)
            {
                ResourceManager.Instance.AddResource(cost.type, cost.amount * 0.5f);
            }

            BuildingGrid.Instance?.RemoveBuilding(building);
            OnBuildingRemoved?.Invoke(building);
            building.DestroyBuilding();
        }

        public bool UpgradeBuilding(Building building)
        {
            if (building == null || !building.CanUpgrade()) return false;

            int nextLevel = building.currentLevel + 1;
            BuildingUpgrade upgrade = building.data.upgrades.Find(u => u.level == nextLevel);

            if (upgrade == null) return false;
            if (!ResourceManager.Instance.HasResources(upgrade.cost)) return false;

            ResourceManager.Instance.SpendResources(upgrade.cost);
            building.StartUpgrade();

            return true;
        }

        public List<BuildingType> GetAvailableBuildingTypes()
        {
            List<BuildingType> types = new List<BuildingType>();
            foreach (BuildingData data in allBuildingData)
            {
                types.Add(data.type);
            }
            return types;
        }
    }
}
