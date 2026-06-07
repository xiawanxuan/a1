using UnityEngine;

namespace MarsBase.Terrain
{
    [System.Serializable]
    public class NoiseSettings
    {
        public float scale = 50f;
        public int octaves = 4;
        [Range(0, 1)] public float persistence = 0.6f;
        public float lacunarity = 2f;
        public Vector2 offset;
        public int seed;
    }

    public static class NoiseGenerator
    {
        public static float[,] GenerateNoiseMap(int width, int height, NoiseSettings settings)
        {
            float[,] noiseMap = new float[width, height];

            System.Random prng = new System.Random(settings.seed);
            Vector2[] octaveOffsets = new Vector2[settings.octaves];

            for (int i = 0; i < settings.octaves; i++)
            {
                float offsetX = prng.Next(-100000, 100000) + settings.offset.x;
                float offsetY = prng.Next(-100000, 100000) + settings.offset.y;
                octaveOffsets[i] = new Vector2(offsetX, offsetY);
            }

            float maxNoiseHeight = float.MinValue;
            float minNoiseHeight = float.MaxValue;

            float halfWidth = width / 2f;
            float halfHeight = height / 2f;

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    float amplitude = 1f;
                    float frequency = 1f;
                    float noiseHeight = 0f;

                    for (int i = 0; i < settings.octaves; i++)
                    {
                        float sampleX = (x - halfWidth) / settings.scale * frequency + octaveOffsets[i].x;
                        float sampleY = (y - halfHeight) / settings.scale * frequency + octaveOffsets[i].y;

                        float perlinValue = Mathf.PerlinNoise(sampleX, sampleY) * 2 - 1;
                        noiseHeight += perlinValue * amplitude;

                        amplitude *= settings.persistence;
                        frequency *= settings.lacunarity;
                    }

                    if (noiseHeight > maxNoiseHeight)
                        maxNoiseHeight = noiseHeight;
                    if (noiseHeight < minNoiseHeight)
                        minNoiseHeight = noiseHeight;

                    noiseMap[x, y] = noiseHeight;
                }
            }

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    noiseMap[x, y] = Mathf.InverseLerp(minNoiseHeight, maxNoiseHeight, noiseMap[x, y]);
                }
            }

            return noiseMap;
        }

        public static float GetNoiseAt(float x, float y, NoiseSettings settings)
        {
            System.Random prng = new System.Random(settings.seed);
            Vector2[] octaveOffsets = new Vector2[settings.octaves];

            for (int i = 0; i < settings.octaves; i++)
            {
                float offsetX = prng.Next(-100000, 100000) + settings.offset.x;
                float offsetY = prng.Next(-100000, 100000) + settings.offset.y;
                octaveOffsets[i] = new Vector2(offsetX, offsetY);
            }

            float amplitude = 1f;
            float frequency = 1f;
            float noiseHeight = 0f;

            for (int i = 0; i < settings.octaves; i++)
            {
                float sampleX = x / settings.scale * frequency + octaveOffsets[i].x;
                float sampleY = y / settings.scale * frequency + octaveOffsets[i].y;

                float perlinValue = Mathf.PerlinNoise(sampleX, sampleY) * 2 - 1;
                noiseHeight += perlinValue * amplitude;

                amplitude *= settings.persistence;
                frequency *= settings.lacunarity;
            }

            return Mathf.Clamp01((noiseHeight + 1f) / 2f);
        }
    }
}
