using UnityEngine;
using MarsBase.Resources;

namespace MarsBase.Terrain
{
    public class TerrainGenerator : MonoBehaviour
    {
        [Header("地形尺寸")]
        public int terrainWidth = 200;
        public int terrainHeight = 200;
        public int terrainDepth = 30;

        [Header("噪点设置")]
        public NoiseSettings heightNoise = new NoiseSettings { scale = 80f, octaves = 5, persistence = 0.5f, lacunarity = 2f, seed = 42 };
        public NoiseSettings detailNoise = new NoiseSettings { scale = 20f, octaves = 3, persistence = 0.6f, lacunarity = 2.5f, seed = 123 };

        [Header("地形调节")]
        [Range(0, 1)] public float flatThreshold = 0.3f;
        public float heightMultiplier = 15f;
        public AnimationCurve heightCurve;

        [Header("资源分布")]
        public NoiseSettings resourceNoise = new NoiseSettings { scale = 30f, octaves = 2, persistence = 0.5f, lacunarity = 2f, seed = 777 };
        [Range(0, 1)] public float ironThreshold = 0.6f;
        [Range(0, 1)] public float copperThreshold = 0.7f;
        [Range(0, 1)] public float silicaThreshold = 0.5f;
        [Range(0, 1)] public float iceThreshold = 0.75f;
        [Range(0, 1)] public float rareEarthThreshold = 0.85f;

        [Header("渲染")]
        public Material terrainMaterial;
        public Color marsBaseColor = new Color(0.8f, 0.4f, 0.2f);
        public Color marsDarkColor = new Color(0.6f, 0.3f, 0.15f);
        public Color marsLightColor = new Color(0.9f, 0.5f, 0.3f);

        private float[,] heightMap;
        private float[,] resourceMap;
        private Mesh terrainMesh;
        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private MeshCollider meshCollider;

        private void Awake()
        {
            InitializeComponents();
        }

        private void OnDestroy()
        {
            if (terrainMesh != null)
            {
                Destroy(terrainMesh);
                terrainMesh = null;
            }
        }

        private void Start()
        {
            GenerateTerrain();
        }

        private void InitializeComponents()
        {
            meshFilter = gameObject.GetComponent<MeshFilter>();
            if (meshFilter == null)
                meshFilter = gameObject.AddComponent<MeshFilter>();

            meshRenderer = gameObject.GetComponent<MeshRenderer>();
            if (meshRenderer == null)
                meshRenderer = gameObject.AddComponent<MeshRenderer>();

            meshCollider = gameObject.GetComponent<MeshCollider>();
            if (meshCollider == null)
                meshCollider = gameObject.AddComponent<MeshCollider>();

            terrainMesh = new Mesh();
            terrainMesh.name = "MarsTerrain";
            meshFilter.mesh = terrainMesh;
        }

        public void GenerateTerrain()
        {
            GenerateHeightMap();
            GenerateResourceMap();
            BuildMesh();
            ApplyMaterial();
            UpdateCollider();
        }

        private void GenerateHeightMap()
        {
            float[,] baseMap = NoiseGenerator.GenerateNoiseMap(terrainWidth + 1, terrainHeight + 1, heightNoise);
            float[,] detailMap = NoiseGenerator.GenerateNoiseMap(terrainWidth + 1, terrainHeight + 1, detailNoise);

            heightMap = new float[terrainWidth + 1, terrainHeight + 1];

            for (int x = 0; x <= terrainWidth; x++)
            {
                for (int z = 0; z <= terrainHeight; z++)
                {
                    float baseHeight = baseMap[x, z];
                    float detailHeight = detailMap[x, z] * 0.3f;

                    float combined = baseHeight + detailHeight * (1f - baseHeight);
                    heightMap[x, z] = heightCurve != null ?
                        heightCurve.Evaluate(combined) * heightMultiplier :
                        combined * heightMultiplier;
                }
            }
        }

        private void GenerateResourceMap()
        {
            resourceMap = NoiseGenerator.GenerateNoiseMap(terrainWidth + 1, terrainHeight + 1, resourceNoise);
        }

        private void BuildMesh()
        {
            int verticesPerLine = terrainWidth + 1;
            Vector3[] vertices = new Vector3[verticesPerLine * verticesPerLine];
            int[] triangles = new int[terrainWidth * terrainHeight * 6];
            Vector2[] uvs = new Vector2[verticesPerLine * verticesPerLine];
            Color[] colors = new Color[verticesPerLine * verticesPerLine];

            int vertIndex = 0;
            int triIndex = 0;

            for (int z = 0; z <= terrainHeight; z++)
            {
                for (int x = 0; x <= terrainWidth; x++)
                {
                    float height = heightMap[x, z];
                    vertices[vertIndex] = new Vector3(x - terrainWidth / 2f, height, z - terrainHeight / 2f);
                    uvs[vertIndex] = new Vector2((float)x / terrainWidth, (float)z / terrainHeight);

                    float normalizedHeight = height / heightMultiplier;
                    colors[vertIndex] = GetTerrainColor(normalizedHeight, x, z);

                    if (x < terrainWidth && z < terrainHeight)
                    {
                        triangles[triIndex] = vertIndex;
                        triangles[triIndex + 1] = vertIndex + verticesPerLine + 1;
                        triangles[triIndex + 2] = vertIndex + 1;
                        triangles[triIndex + 3] = vertIndex;
                        triangles[triIndex + 4] = vertIndex + verticesPerLine;
                        triangles[triIndex + 5] = vertIndex + verticesPerLine + 1;
                        triIndex += 6;
                    }

                    vertIndex++;
                }
            }

            terrainMesh.Clear();
            terrainMesh.vertices = vertices;
            terrainMesh.triangles = triangles;
            terrainMesh.uv = uvs;
            terrainMesh.colors = colors;
            terrainMesh.RecalculateNormals();
            terrainMesh.RecalculateBounds();
        }

        private Color GetTerrainColor(float normalizedHeight, int x, int z)
        {
            float resourceValue = resourceMap[x, z];
            Color baseColor;

            if (normalizedHeight < 0.3f)
            {
                baseColor = Color.Lerp(marsDarkColor, marsBaseColor, normalizedHeight / 0.3f);
            }
            else if (normalizedHeight < 0.7f)
            {
                baseColor = Color.Lerp(marsBaseColor, marsLightColor, (normalizedHeight - 0.3f) / 0.4f);
            }
            else
            {
                baseColor = Color.Lerp(marsLightColor, Color.white * 0.8f, (normalizedHeight - 0.7f) / 0.3f);
            }

            if (resourceValue > ironThreshold)
            {
                baseColor = Color.Lerp(baseColor, new Color(0.7f, 0.2f, 0.1f), (resourceValue - ironThreshold) / (1 - ironThreshold) * 0.5f);
            }

            return baseColor;
        }

        private void ApplyMaterial()
        {
            if (terrainMaterial != null)
            {
                meshRenderer.sharedMaterial = terrainMaterial;
            }
            else
            {
                Shader shader = Shader.Find("Standard");
                Material mat = new Material(shader);
                mat.color = marsBaseColor;
                meshRenderer.sharedMaterial = mat;
            }
        }

        private void UpdateCollider()
        {
            if (meshCollider != null)
            {
                meshCollider.sharedMesh = null;
                meshCollider.sharedMesh = terrainMesh;
            }
        }

        public float GetHeightAt(Vector3 worldPosition)
        {
            if (heightMap == null) return 0f;

            Vector3 localPos = transform.InverseTransformPoint(worldPosition);
            float x = localPos.x + terrainWidth / 2f;
            float z = localPos.z + terrainHeight / 2f;

            int x0 = Mathf.FloorToInt(x);
            int z0 = Mathf.FloorToInt(z);
            int x1 = x0 + 1;
            int z1 = z0 + 1;

            x0 = Mathf.Clamp(x0, 0, terrainWidth);
            x1 = Mathf.Clamp(x1, 0, terrainWidth);
            z0 = Mathf.Clamp(z0, 0, terrainHeight);
            z1 = Mathf.Clamp(z1, 0, terrainHeight);

            float fx = x - Mathf.Floor(x);
            float fz = z - Mathf.Floor(z);

            float h00 = heightMap[x0, z0];
            float h10 = heightMap[x1, z0];
            float h01 = heightMap[x0, z1];
            float h11 = heightMap[x1, z1];

            float h0 = Mathf.Lerp(h00, h10, fx);
            float h1 = Mathf.Lerp(h01, h11, fx);
            float height = Mathf.Lerp(h0, h1, fz);

            return height + transform.position.y;
        }

        public bool IsSlopeAt(Vector3 worldPosition)
        {
            if (heightMap == null) return false;

            Vector3 localPos = transform.InverseTransformPoint(worldPosition);
            float x = localPos.x + terrainWidth / 2f;
            float z = localPos.z + terrainHeight / 2f;

            int xi = Mathf.FloorToInt(Mathf.Clamp(x, 0, terrainWidth));
            int zi = Mathf.FloorToInt(Mathf.Clamp(z, 0, terrainHeight));

            float normalizedHeight = heightMap[xi, zi] / heightMultiplier;
            return normalizedHeight < flatThreshold || normalizedHeight > 1f - flatThreshold;
        }

        public float GetResourceRichness(Vector3 worldPosition, ResourceType resourceType)
        {
            if (resourceMap == null || heightMap == null) return 0f;

            Vector3 localPos = transform.InverseTransformPoint(worldPosition);
            float x = localPos.x + terrainWidth / 2f;
            float z = localPos.z + terrainHeight / 2f;

            int xi = Mathf.FloorToInt(Mathf.Clamp(x, 0, terrainWidth));
            int zi = Mathf.FloorToInt(Mathf.Clamp(z, 0, terrainHeight));

            float resourceValue = resourceMap[xi, zi];
            float heightValue = heightMap[xi, zi] / heightMultiplier;

            float threshold = resourceType switch
            {
                ResourceType.IronOre => ironThreshold,
                ResourceType.CopperOre => copperThreshold,
                ResourceType.Silica => silicaThreshold,
                ResourceType.Ice => iceThreshold,
                ResourceType.RareEarth => rareEarthThreshold,
                _ => 0.5f
            };

            if (resourceType == ResourceType.Ice)
            {
                return Mathf.Clamp01((resourceValue - threshold + heightValue * 0.3f) / (1f - threshold));
            }

            return Mathf.Clamp01((resourceValue - threshold) / (1f - threshold));
        }

        public bool HasResourceNear(Vector3 position, ResourceType resourceType, float radius = 5f)
        {
            int samples = 8;
            for (int i = 0; i < samples; i++)
            {
                float angle = (float)i / samples * Mathf.PI * 2;
                Vector3 samplePos = position + new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
                if (GetResourceRichness(samplePos, resourceType) > 0.1f)
                    return true;
            }
            return false;
        }

        public void RegenerateWithSeed(int seed)
        {
            heightNoise.seed = seed;
            detailNoise.seed = seed + 100;
            resourceNoise.seed = seed + 200;
            GenerateTerrain();
        }

        public Bounds GetTerrainBounds()
        {
            return new Bounds(
                transform.position + new Vector3(0, heightMultiplier / 2f, 0),
                new Vector3(terrainWidth, heightMultiplier * 2, terrainHeight)
            );
        }
    }
}
