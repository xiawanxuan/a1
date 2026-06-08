using UnityEngine;

namespace MarsBase.Settings
{
    [CreateAssetMenu(fileName = "GameSettings", menuName = "Mars Base/Game Settings")]
    public class GameSettings : ScriptableObject
    {
        [Header("难度设置")]
        public Difficulty difficulty = Difficulty.Normal;
        public float resourceMultiplier = 1f;
        public float consumptionMultiplier = 1f;
        public float startDayLength = 120f;

        [Header("地形设置")]
        public int terrainSize = 200;
        public int terrainHeight = 30;
        public int mapSeed = 42;
        public bool randomSeed = true;

        [Header("初始资源")]
        public int startingPopulation = 5;
        public int startingIronOre = 100;
        public int startingIronIngot = 80;
        public int startingWater = 150;
        public int startingFood = 100;
        public int startingEnergy = 100;

        [Header("图形设置")]
        public bool enableDayNightCycle = true;
        public bool enableFog = true;
        public bool enableStars = true;

        [Header("音频设置")]
        [Range(0, 1)] public float masterVolume = 0.8f;
        [Range(0, 1)] public float musicVolume = 0.5f;
        [Range(0, 1)] public float sfxVolume = 0.7f;

        [Header("控制设置")]
        public bool invertMouseY = false;
        public float mouseSensitivity = 1f;
        public bool edgeScrolling = true;

        public int GetEffectiveSeed()
        {
            return randomSeed ? Random.Range(0, int.MaxValue) : mapSeed;
        }

        public float GetDayLength()
        {
            return difficulty switch
            {
                Difficulty.Easy => startDayLength * 1.5f,
                Difficulty.Normal => startDayLength,
                Difficulty.Hard => startDayLength * 0.7f,
                _ => startDayLength
            };
        }
    }

    public enum Difficulty
    {
        Easy,
        Normal,
        Hard,
        Brutal
    }
}
