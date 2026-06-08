using System.Collections.Generic;
using UnityEngine;

namespace MarsBase.Buildings
{
    public class BuildingGrid : MonoBehaviour
    {
        public static BuildingGrid Instance { get; private set; }

        [Header("网格设置")]
        public int width = 100;
        public int height = 100;
        public float cellSize = 2f;
        public Vector3 originPosition = Vector3.zero;

        [Header("地形")]
        public Terrain.TerrainGenerator terrain;

        private Building[,] grid;
        private float[,] terrainHeights;
        private bool[,] terrainSlopes;
        private bool isInitialized = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeGrid();
        }

        private void OnDestroy()
        {
            if (grid != null)
            {
                for (int x = 0; x < width; x++)
                {
                    for (int z = 0; z < height; z++)
                    {
                        grid[x, z] = null;
                    }
                }
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeGrid()
        {
            if (width <= 0) width = 100;
            if (height <= 0) height = 100;
            if (cellSize <= 0) cellSize = 2f;

            grid = new Building[width, height];
            terrainHeights = new float[width, height];
            terrainSlopes = new bool[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    terrainHeights[x, z] = 0f;
                    terrainSlopes[x, z] = false;
                    grid[x, z] = null;
                }
            }

            isInitialized = true;
        }

        public void UpdateTerrainData()
        {
            if (terrain == null) return;
            if (!isInitialized) InitializeGrid();

            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    Vector3 worldPos = new Vector3(
                        x * cellSize + originPosition.x,
                        0,
                        z * cellSize + originPosition.z
                    );
                    terrainHeights[x, z] = terrain.GetHeightAt(worldPos);
                    terrainSlopes[x, z] = terrain.IsSlopeAt(worldPos);
                }
            }
        }

        public Vector3 GridToWorld(Vector2Int gridPos)
        {
            if (!isInitialized) InitializeGrid();

            int x = Mathf.Clamp(gridPos.x, 0, width - 1);
            int z = Mathf.Clamp(gridPos.y, 0, height - 1);

            return new Vector3(
                x * cellSize + originPosition.x,
                terrainHeights[x, z],
                z * cellSize + originPosition.z
            );
        }

        public Vector2Int WorldToGrid(Vector3 worldPos)
        {
            if (!isInitialized) InitializeGrid();

            float x = (worldPos.x - originPosition.x) / cellSize;
            float z = (worldPos.z - originPosition.z) / cellSize;

            int gridX = Mathf.FloorToInt(x);
            int gridZ = Mathf.FloorToInt(z);

            return new Vector2Int(
                Mathf.Clamp(gridX, 0, width - 1),
                Mathf.Clamp(gridZ, 0, height - 1)
            );
        }

        public bool IsWithinBounds(Vector2Int pos)
        {
            if (!isInitialized) return false;
            return pos.x >= 0 && pos.x < width && pos.y >= 0 && pos.y < height;
        }

        public bool IsAreaWithinBounds(Vector2Int pos, Vector2Int size)
        {
            if (!isInitialized) return false;
            if (size.x <= 0 || size.y <= 0) return false;

            return pos.x >= 0 && pos.x + size.x <= width &&
                   pos.y >= 0 && pos.y + size.y <= height;
        }

        public bool IsCellOccupied(Vector2Int pos)
        {
            if (!isInitialized) return true;
            if (!IsWithinBounds(pos)) return true;
            return grid[pos.x, pos.y] != null;
        }

        public bool IsAreaOccupied(Vector2Int pos, Vector2Int size)
        {
            if (!IsAreaWithinBounds(pos, size)) return true;

            for (int x = 0; x < size.x; x++)
            {
                for (int z = 0; z < size.y; z++)
                {
                    if (grid[pos.x + x, pos.y + z] != null)
                        return true;
                }
            }
            return false;
        }

        public bool IsAreaFlat(Vector2Int pos, Vector2Int size)
        {
            if (!IsAreaWithinBounds(pos, size)) return false;

            for (int x = 0; x < size.x; x++)
            {
                for (int z = 0; z < size.y; z++)
                {
                    if (terrainSlopes[pos.x + x, pos.y + z])
                        return false;
                }
            }
            return true;
        }

        public float GetAreaMinHeight(Vector2Int pos, Vector2Int size)
        {
            if (!IsAreaWithinBounds(pos, size)) return 0f;

            float minHeight = float.MaxValue;
            for (int x = 0; x < size.x; x++)
            {
                for (int z = 0; z < size.y; z++)
                {
                    float h = terrainHeights[pos.x + x, pos.y + z];
                    if (h < minHeight) minHeight = h;
                }
            }
            return minHeight;
        }

        public float GetAreaMaxHeight(Vector2Int pos, Vector2Int size)
        {
            if (!IsAreaWithinBounds(pos, size)) return 0f;

            float maxHeight = float.MinValue;
            for (int x = 0; x < size.x; x++)
            {
                for (int z = 0; z < size.y; z++)
                {
                    float h = terrainHeights[pos.x + x, pos.y + z];
                    if (h > maxHeight) maxHeight = h;
                }
            }
            return maxHeight;
        }

        public float GetHeightVariance(Vector2Int pos, Vector2Int size)
        {
            if (!IsAreaWithinBounds(pos, size)) return 0f;
            return GetAreaMaxHeight(pos, size) - GetAreaMinHeight(pos, size);
        }

        public bool CanPlaceBuilding(Vector2Int pos, Vector2Int size, bool requiresFlat = true)
        {
            if (!IsAreaWithinBounds(pos, size)) return false;
            if (IsAreaOccupied(pos, size)) return false;
            if (requiresFlat && !IsAreaFlat(pos, size)) return false;
            return true;
        }

        public bool PlaceBuilding(Building building, Vector2Int pos)
        {
            if (building == null || building.data == null) return false;

            Vector2Int size = GetBuildingSize(building);
            if (!CanPlaceBuilding(pos, size, building.data.requiresFlatGround))
                return false;

            for (int x = 0; x < size.x; x++)
            {
                for (int z = 0; z < size.y; z++)
                {
                    grid[pos.x + x, pos.y + z] = building;
                }
            }

            building.gridPosition = pos;
            return true;
        }

        public void RemoveBuilding(Building building)
        {
            if (building == null) return;

            Vector2Int pos = building.gridPosition;
            Vector2Int size = GetBuildingSize(building);

            if (!IsAreaWithinBounds(pos, size)) return;

            for (int x = 0; x < size.x; x++)
            {
                for (int z = 0; z < size.y; z++)
                {
                    if (grid[pos.x + x, pos.y + z] == building)
                    {
                        grid[pos.x + x, pos.y + z] = null;
                    }
                }
            }
        }

        public Vector2Int GetBuildingSize(Building building)
        {
            if (building == null || building.data == null) return Vector2Int.one;
            return GetRotatedSize(building.data.size, building.rotation);
        }

        private Vector2Int GetRotatedSize(Vector2Int size, int rotation)
        {
            int rot = ((rotation % 4) + 4) % 4;
            if (rot == 1 || rot == 3)
            {
                return new Vector2Int(size.y, size.x);
            }
            return size;
        }

        public Building GetBuildingAt(Vector2Int pos)
        {
            if (!IsWithinBounds(pos)) return null;
            return grid[pos.x, pos.y];
        }

        public Building GetBuildingAtWorldPos(Vector3 worldPos)
        {
            Vector2Int gridPos = WorldToGrid(worldPos);
            return GetBuildingAt(gridPos);
        }

        public List<Building> GetAllBuildings()
        {
            List<Building> buildings = new List<Building>();
            if (!isInitialized) return buildings;

            HashSet<Building> seen = new HashSet<Building>();

            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    Building b = grid[x, z];
                    if (b != null && b.gameObject != null && seen.Add(b))
                    {
                        buildings.Add(b);
                    }
                }
            }

            return buildings;
        }

        public float GetTerrainHeight(Vector2Int gridPos)
        {
            if (!IsWithinBounds(gridPos)) return 0f;
            return terrainHeights[gridPos.x, gridPos.y];
        }

        public float GetAverageHeight(Vector2Int pos, Vector2Int size)
        {
            if (!IsAreaWithinBounds(pos, size)) return 0f;

            float total = 0f;
            int count = 0;

            for (int x = 0; x < size.x; x++)
            {
                for (int z = 0; z < size.y; z++)
                {
                    total += terrainHeights[pos.x + x, pos.y + z];
                    count++;
                }
            }

            return count > 0 ? total / count : 0f;
        }

        public List<Building> GetBuildingsInRadius(Vector2Int center, float radius)
        {
            List<Building> result = new List<Building>();
            if (!isInitialized) return result;

            HashSet<Building> seen = new HashSet<Building>();
            int radiusInt = Mathf.CeilToInt(radius);

            for (int x = -radiusInt; x <= radiusInt; x++)
            {
                for (int z = -radiusInt; z <= radiusInt; z++)
                {
                    Vector2Int pos = new Vector2Int(center.x + x, center.y + z);
                    if (!IsWithinBounds(pos)) continue;

                    float dist = Mathf.Sqrt(x * x + z * z);
                    if (dist > radius) continue;

                    Building b = grid[pos.x, pos.y];
                    if (b != null && b.gameObject != null && seen.Add(b))
                    {
                        result.Add(b);
                    }
                }
            }

            return result;
        }

        public void ClearAll()
        {
            if (!isInitialized) return;

            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    grid[x, z] = null;
                }
            }
        }

        public void OnDrawGizmosSelected()
        {
            if (!isInitialized || grid == null) return;

            Gizmos.color = new Color(1f, 1f, 0f, 0.1f);
            Gizmos.DrawWireCube(
                new Vector3(width * cellSize * 0.5f + originPosition.x, 0, height * cellSize * 0.5f + originPosition.z),
                new Vector3(width * cellSize, 1f, height * cellSize)
            );

            Gizmos.color = Color.yellow * 0.3f;
            HashSet<Building> drawn = new HashSet<Building>();

            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    Building b = grid[x, z];
                    if (b != null && drawn.Add(b))
                    {
                        Vector2Int size = GetBuildingSize(b);
                        Vector3 worldPos = GridToWorld(b.gridPosition);
                        Vector3 cubeSize = new Vector3(size.x * cellSize, 2f, size.y * cellSize);
                        Gizmos.DrawCube(worldPos + cubeSize * 0.5f, cubeSize * 0.95f);
                    }
                }
            }
        }
    }
}
