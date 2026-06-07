using System.Collections.Generic;
using UnityEngine;

namespace MarsBase.Buildings
{
    public class BuildingGrid : MonoBehaviour
    {
        public static BuildingGrid Instance { get; private set; }

        [Header("网格设置")]
        public int width = 50;
        public int height = 50;
        public float cellSize = 2f;
        public Vector3 originPosition = Vector3.zero;

        [Header("地形")]
        public Terrain.TerrainGenerator terrain;

        private Building[,] grid;
        private float[,] terrainHeights;
        private bool[,] terrainSlopes;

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

        private void InitializeGrid()
        {
            grid = new Building[width, height];
            terrainHeights = new float[width, height];
            terrainSlopes = new bool[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    terrainHeights[x, z] = 0f;
                    terrainSlopes[x, z] = false;
                }
            }
        }

        public void UpdateTerrainData()
        {
            if (terrain == null) return;

            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    Vector3 worldPos = GridToWorld(new Vector2Int(x, z));
                    terrainHeights[x, z] = terrain.GetHeightAt(worldPos);
                    terrainSlopes[x, z] = terrain.IsSlopeAt(worldPos);
                }
            }
        }

        public Vector3 GridToWorld(Vector2Int gridPos)
        {
            return new Vector3(
                gridPos.x * cellSize + originPosition.x,
                terrainHeights[gridPos.x, gridPos.y],
                gridPos.y * cellSize + originPosition.z
            );
        }

        public Vector2Int WorldToGrid(Vector3 worldPos)
        {
            int x = Mathf.FloorToInt((worldPos.x - originPosition.x) / cellSize);
            int z = Mathf.FloorToInt((worldPos.z - originPosition.z) / cellSize);
            return new Vector2Int(Mathf.Clamp(x, 0, width - 1), Mathf.Clamp(z, 0, height - 1));
        }

        public bool IsWithinBounds(Vector2Int pos)
        {
            return pos.x >= 0 && pos.x < width && pos.y >= 0 && pos.y < height;
        }

        public bool IsAreaWithinBounds(Vector2Int pos, Vector2Int size)
        {
            return pos.x >= 0 && pos.x + size.x <= width &&
                   pos.y >= 0 && pos.y + size.y <= height;
        }

        public bool IsCellOccupied(Vector2Int pos)
        {
            if (!IsWithinBounds(pos)) return true;
            return grid[pos.x, pos.y] != null;
        }

        public bool IsAreaOccupied(Vector2Int pos, Vector2Int size)
        {
            for (int x = 0; x < size.x; x++)
            {
                for (int z = 0; z < size.y; z++)
                {
                    if (IsCellOccupied(new Vector2Int(pos.x + x, pos.y + z)))
                        return true;
                }
            }
            return false;
        }

        public bool IsAreaFlat(Vector2Int pos, Vector2Int size)
        {
            for (int x = 0; x < size.x; x++)
            {
                for (int z = 0; z < size.y; z++)
                {
                    Vector2Int cellPos = new Vector2Int(pos.x + x, pos.y + z);
                    if (!IsWithinBounds(cellPos)) return false;
                    if (terrainSlopes[cellPos.x, cellPos.y]) return false;
                }
            }
            return true;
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
            if (!CanPlaceBuilding(pos, building.data.size, building.data.requiresFlatGround))
                return false;

            for (int x = 0; x < building.data.size.x; x++)
            {
                for (int z = 0; z < building.data.size.y; z++)
                {
                    grid[pos.x + x, pos.y + z] = building;
                }
            }

            building.gridPosition = pos;
            return true;
        }

        public void RemoveBuilding(Building building)
        {
            Vector2Int pos = building.gridPosition;
            Vector2Int size = building.data.size;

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

        public Building GetBuildingAt(Vector2Int pos)
        {
            if (!IsWithinBounds(pos)) return null;
            return grid[pos.x, pos.y];
        }

        public List<Building> GetAllBuildings()
        {
            List<Building> buildings = new List<Building>();
            HashSet<Building> seen = new HashSet<Building>();

            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    Building b = grid[x, z];
                    if (b != null && seen.Add(b))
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
            float total = 0f;
            int count = 0;

            for (int x = 0; x < size.x; x++)
            {
                for (int z = 0; z < size.y; z++)
                {
                    Vector2Int cellPos = new Vector2Int(pos.x + x, pos.y + z);
                    if (IsWithinBounds(cellPos))
                    {
                        total += terrainHeights[cellPos.x, cellPos.y];
                        count++;
                    }
                }
            }

            return count > 0 ? total / count : 0f;
        }

        public void OnDrawGizmosSelected()
        {
            if (grid == null) return;

            Gizmos.color = Color.yellow * 0.3f;
            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    if (grid[x, z] != null)
                    {
                        Vector3 worldPos = GridToWorld(new Vector2Int(x, z));
                        Gizmos.DrawCube(worldPos + Vector3.up * 0.5f, Vector3.one * cellSize * 0.9f);
                    }
                }
            }
        }
    }
}
