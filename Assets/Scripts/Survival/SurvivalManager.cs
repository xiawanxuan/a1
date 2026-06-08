using UnityEngine;
using MarsBase.Resources;
using MarsBase.Settings;

namespace MarsBase.Survival
{
    public class SurvivalManager : MonoBehaviour
    {
        public static SurvivalManager Instance { get; private set; }

        [Header("人口")]
        [SerializeField] private int currentPopulation = 5;
        [SerializeField] private int maxPopulation = 10;
        [SerializeField] private int initialWorkers = 3;

        [Header("生命维持消耗 (每人每秒)")]
        [SerializeField] private float oxygenPerPerson = 0.02f;
        [SerializeField] private float waterPerPerson = 0.015f;
        [SerializeField] private float foodPerPerson = 0.01f;

        [Header("生命体征")]
        [Range(0, 100)] public float oxygenLevel = 100f;
        [Range(0, 100)] public float waterLevel = 100f;
        [Range(0, 100)] public float foodLevel = 100f;
        [Range(0, 100)] public float morale = 80f;

        [Header("游戏状态")]
        public bool gameOver = false;
        public GameOverReason gameOverReason;

        public int CurrentPopulation => currentPopulation;
        public int MaxPopulation => maxPopulation;
        public int AvailableWorkers => Mathf.Max(0, currentPopulation - AssignedWorkers);
        public int AssignedWorkers { get; private set; }

        public System.Action<int> OnPopulationChanged;
        public System.Action<int> OnMaxPopulationChanged;
        public System.Action<float, float, float> OnVitalsChanged;
        public System.Action<GameOverReason> OnGameOver;

        private float oxygenAccumulator;
        private float waterAccumulator;
        private float foodAccumulator;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            SubscribeToEvents();
            RecalculateMaxPopulation();
        }

        private void SubscribeToEvents()
        {
            if (Buildings.BuildingManager.Instance != null)
            {
                Buildings.BuildingManager.Instance.OnBuildingCreated += HandleBuildingCreated;
                Buildings.BuildingManager.Instance.OnBuildingRemoved += HandleBuildingRemoved;
            }
        }

        private void OnDestroy()
        {
            if (Buildings.BuildingManager.Instance != null)
            {
                Buildings.BuildingManager.Instance.OnBuildingCreated -= HandleBuildingCreated;
                Buildings.BuildingManager.Instance.OnBuildingRemoved -= HandleBuildingRemoved;
            }

            OnPopulationChanged = null;
            OnMaxPopulationChanged = null;
            OnVitalsChanged = null;
            OnGameOver = null;

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleBuildingCreated(Buildings.Building building)
        {
            RecalculateMaxPopulation();
        }

        private void HandleBuildingRemoved(Buildings.Building building)
        {
            RecalculateMaxPopulation();
        }

        private void Update()
        {
            if (gameOver) return;
            if (Core.GameManager.Instance != null && Core.GameManager.Instance.IsPaused)
                return;

            UpdateVitals();
            CheckGameOver();
        }

        private void UpdateVitals()
        {
            if (ResourceManager.Instance == null) return;

            float difficultyConsumptionMult = DifficultyManager.Instance != null ?
                DifficultyManager.Instance.ConsumptionMultiplier : 1f;

            float oxygenProduction = ResourceManager.Instance.GetProductionRate(ResourceType.Oxygen);
            float oxygenConsumption = currentPopulation * oxygenPerPerson * difficultyConsumptionMult;
            oxygenAccumulator += (oxygenProduction - oxygenConsumption) * Time.deltaTime;
            oxygenLevel = Mathf.Clamp(oxygenLevel + oxygenAccumulator * 0.1f, 0, 100);
            oxygenAccumulator = Mathf.Clamp(oxygenAccumulator, -1f, 1f);

            float waterProduction = ResourceManager.Instance.GetProductionRate(ResourceType.Water);
            float waterConsumption = currentPopulation * waterPerPerson * difficultyConsumptionMult;
            waterAccumulator += (waterProduction - waterConsumption) * Time.deltaTime;
            waterLevel = Mathf.Clamp(waterLevel + waterAccumulator * 0.1f, 0, 100);
            waterAccumulator = Mathf.Clamp(waterAccumulator, -1f, 1f);

            float foodProduction = ResourceManager.Instance.GetProductionRate(ResourceType.Food);
            float foodConsumption = currentPopulation * foodPerPerson * difficultyConsumptionMult;
            foodAccumulator += (foodProduction - foodConsumption) * Time.deltaTime;
            foodLevel = Mathf.Clamp(foodLevel + foodAccumulator * 0.1f, 0, 100);
            foodAccumulator = Mathf.Clamp(foodAccumulator, -1f, 1f);

            UpdateMorale();

            OnVitalsChanged?.Invoke(oxygenLevel, waterLevel, foodLevel);
        }

        private void UpdateMorale()
        {
            float targetMorale = 100f;

            if (oxygenLevel < 30f)
                targetMorale -= 30f;
            else if (oxygenLevel < 60f)
                targetMorale -= 15f;

            if (waterLevel < 30f)
                targetMorale -= 25f;
            else if (waterLevel < 60f)
                targetMorale -= 10f;

            if (foodLevel < 30f)
                targetMorale -= 20f;
            else if (foodLevel < 60f)
                targetMorale -= 8f;

            morale = Mathf.Lerp(morale, targetMorale, Time.deltaTime * 0.1f);
        }

        private void CheckGameOver()
        {
            if (oxygenLevel <= 0f)
            {
                TriggerGameOver(GameOverReason.OxygenDepleted);
            }
            else if (waterLevel <= 0f)
            {
                TriggerGameOver(GameOverReason.WaterDepleted);
            }
            else if (foodLevel <= 0f)
            {
                TriggerGameOver(GameOverReason.FoodDepleted);
            }
            else if (currentPopulation <= 0)
            {
                TriggerGameOver(GameOverReason.NoPopulation);
            }
        }

        private void TriggerGameOver(GameOverReason reason)
        {
            gameOver = true;
            gameOverReason = reason;
            OnGameOver?.Invoke(reason);
            Core.GameManager.Instance?.SetPause(true);
        }

        public void AddPopulation(int amount)
        {
            currentPopulation = Mathf.Min(currentPopulation + amount, maxPopulation);
            OnPopulationChanged?.Invoke(currentPopulation);
        }

        public void RemovePopulation(int amount)
        {
            currentPopulation = Mathf.Max(0, currentPopulation - amount);
            OnPopulationChanged?.Invoke(currentPopulation);
        }

        public void SetPopulation(int amount)
        {
            currentPopulation = Mathf.Clamp(amount, 0, maxPopulation);
            OnPopulationChanged?.Invoke(currentPopulation);
        }

        public void RecalculateMaxPopulation()
        {
            int newMax = 0;

            if (Buildings.BuildingManager.Instance != null)
            {
                List<Buildings.Building> buildings = Buildings.BuildingManager.Instance.GetAllBuildings();
                if (buildings != null)
                {
                    foreach (Buildings.Building building in buildings)
                    {
                        if (building != null && building.IsActive && building.data != null)
                        {
                            newMax += building.GetPopulationCapacity();
                        }
                    }
                }
            }

            maxPopulation = Mathf.Max(1, newMax);

            if (currentPopulation > maxPopulation)
            {
                currentPopulation = maxPopulation;
                OnPopulationChanged?.Invoke(currentPopulation);
            }

            OnMaxPopulationChanged?.Invoke(maxPopulation);
        }

        public bool CanAssignWorkers(int amount)
        {
            return AvailableWorkers >= amount;
        }

        public void AssignWorkers(int amount)
        {
            AssignedWorkers += amount;
        }

        public void UnassignWorkers(int amount)
        {
            AssignedWorkers = Mathf.Max(0, AssignedWorkers - amount);
        }

        public void RestartGame()
        {
            currentPopulation = 5;
            maxPopulation = 10;
            oxygenLevel = 100f;
            waterLevel = 100f;
            foodLevel = 100f;
            morale = 80f;
            gameOver = false;
            AssignedWorkers = 0;

            OnPopulationChanged?.Invoke(currentPopulation);
            OnVitalsChanged?.Invoke(oxygenLevel, waterLevel, foodLevel);
        }

        public float GetOverallSurvivalRating()
        {
            return (oxygenLevel + waterLevel + foodLevel + morale) / 4f;
        }
    }

    public enum GameOverReason
    {
        OxygenDepleted,
        WaterDepleted,
        FoodDepleted,
        NoPopulation,
        EnergyDepleted
    }
}
