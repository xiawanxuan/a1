using UnityEngine;
using MarsBase.Resources;

namespace MarsBase.Settings
{
    public class DifficultyManager : MonoBehaviour
    {
        public static DifficultyManager Instance { get; private set; }

        [Header("当前设置")]
        public Difficulty currentDifficulty = Difficulty.Normal;
        public GameSettings activeSettings;

        [Header("难度参数")]
        [SerializeField] private DifficultyPreset easyPreset;
        [SerializeField] private DifficultyPreset normalPreset;
        [SerializeField] private DifficultyPreset hardPreset;
        [SerializeField] private DifficultyPreset brutalPreset;

        public System.Action<Difficulty> OnDifficultyChanged;

        public float ProductionMultiplier { get; private set; }
        public float ConsumptionMultiplier { get; private set; }
        public float BuildTimeMultiplier { get; private set; }
        public float ResourceGainMultiplier { get; private set; }
        public float ResearchSpeedMultiplier { get; private set; }
        public float StartingResourcesMultiplier { get; private set; }
        public float DisasterChanceMultiplier { get; private set; }
        public float TradeProfitMultiplier { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializePresets();
            ApplyDifficulty(currentDifficulty);
        }

        private void OnDestroy()
        {
            OnDifficultyChanged = null;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializePresets()
        {
            easyPreset = new DifficultyPreset
            {
                name = "简单",
                productionMultiplier = 1.5f,
                consumptionMultiplier = 0.7f,
                buildTimeMultiplier = 0.7f,
                resourceGainMultiplier = 1.5f,
                researchSpeedMultiplier = 1.5f,
                startingResourcesMultiplier = 2f,
                disasterChanceMultiplier = 0.3f,
                tradeProfitMultiplier = 1.2f
            };

            normalPreset = new DifficultyPreset
            {
                name = "普通",
                productionMultiplier = 1f,
                consumptionMultiplier = 1f,
                buildTimeMultiplier = 1f,
                resourceGainMultiplier = 1f,
                researchSpeedMultiplier = 1f,
                startingResourcesMultiplier = 1f,
                disasterChanceMultiplier = 1f,
                tradeProfitMultiplier = 1f
            };

            hardPreset = new DifficultyPreset
            {
                name = "困难",
                productionMultiplier = 0.75f,
                consumptionMultiplier = 1.3f,
                buildTimeMultiplier = 1.3f,
                resourceGainMultiplier = 0.75f,
                researchSpeedMultiplier = 0.7f,
                startingResourcesMultiplier = 0.7f,
                disasterChanceMultiplier = 1.8f,
                tradeProfitMultiplier = 0.85f
            };

            brutalPreset = new DifficultyPreset
            {
                name = "极难",
                productionMultiplier = 0.5f,
                consumptionMultiplier = 1.8f,
                buildTimeMultiplier = 1.6f,
                resourceGainMultiplier = 0.5f,
                researchSpeedMultiplier = 0.5f,
                startingResourcesMultiplier = 0.4f,
                disasterChanceMultiplier = 3f,
                tradeProfitMultiplier = 0.6f
            };
        }

        public void SetDifficulty(Difficulty difficulty)
        {
            if (currentDifficulty == difficulty) return;
            currentDifficulty = difficulty;
            ApplyDifficulty(difficulty);
            OnDifficultyChanged?.Invoke(difficulty);
        }

        private void ApplyDifficulty(Difficulty difficulty)
        {
            DifficultyPreset preset = GetPreset(difficulty);

            ProductionMultiplier = preset.productionMultiplier;
            ConsumptionMultiplier = preset.consumptionMultiplier;
            BuildTimeMultiplier = preset.buildTimeMultiplier;
            ResourceGainMultiplier = preset.resourceGainMultiplier;
            ResearchSpeedMultiplier = preset.researchSpeedMultiplier;
            StartingResourcesMultiplier = preset.startingResourcesMultiplier;
            DisasterChanceMultiplier = preset.disasterChanceMultiplier;
            TradeProfitMultiplier = preset.tradeProfitMultiplier;
        }

        public DifficultyPreset GetPreset(Difficulty difficulty)
        {
            return difficulty switch
            {
                Difficulty.Easy => easyPreset,
                Difficulty.Normal => normalPreset,
                Difficulty.Hard => hardPreset,
                Difficulty.Brutal => brutalPreset,
                _ => normalPreset
            };
        }

        public DifficultyPreset GetCurrentPreset()
        {
            return GetPreset(currentDifficulty);
        }

        public string GetDifficultyName(Difficulty difficulty)
        {
            return GetPreset(difficulty).name;
        }

        public float AdjustProduction(float baseProduction)
        {
            return baseProduction * ProductionMultiplier;
        }

        public float AdjustConsumption(float baseConsumption)
        {
            return baseConsumption * ConsumptionMultiplier;
        }

        public float AdjustBuildTime(float baseTime)
        {
            return baseTime * BuildTimeMultiplier;
        }

        public float AdjustResourceGain(float baseGain)
        {
            return baseGain * ResourceGainMultiplier;
        }

        public float AdjustResearchSpeed(float baseSpeed)
        {
            return baseSpeed * ResearchSpeedMultiplier;
        }

        public float AdjustTradePrice(float basePrice, bool isBuying)
        {
            if (isBuying)
            {
                return basePrice / TradeProfitMultiplier;
            }
            else
            {
                return basePrice * TradeProfitMultiplier;
            }
        }
    }

    [System.Serializable]
    public class DifficultyPreset
    {
        public string name;
        public float productionMultiplier = 1f;
        public float consumptionMultiplier = 1f;
        public float buildTimeMultiplier = 1f;
        public float resourceGainMultiplier = 1f;
        public float researchSpeedMultiplier = 1f;
        public float startingResourcesMultiplier = 1f;
        public float disasterChanceMultiplier = 1f;
        public float tradeProfitMultiplier = 1f;
    }
}
