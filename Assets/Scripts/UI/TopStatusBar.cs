using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MarsBase.Core;
using MarsBase.Survival;

namespace MarsBase.UI
{
    public class TopStatusBar : MonoBehaviour
    {
        [Header("时间显示")]
        public TextMeshProUGUI solText;
        public TextMeshProUGUI timeText;
        public Image dayNightIndicator;

        [Header("人口显示")]
        public TextMeshProUGUI populationText;
        public Image populationIcon;

        [Header("生命体征")]
        public Slider oxygenBar;
        public TextMeshProUGUI oxygenText;
        public Slider waterBar;
        public TextMeshProUGUI waterText;
        public Slider foodBar;
        public TextMeshProUGUI foodText;
        public Slider moraleBar;
        public TextMeshProUGUI moraleText;

        [Header("控制按钮")]
        public Button pauseButton;
        public TextMeshProUGUI pauseButtonText;
        public Button speedButton;
        public TextMeshProUGUI speedButtonText;

        [Header("颜色")]
        public Color dayColor = new Color(1f, 0.9f, 0.7f);
        public Color nightColor = new Color(0.2f, 0.2f, 0.5f);
        public Color goodColor = Color.green;
        public Color warningColor = Color.yellow;
        public Color criticalColor = Color.red;

        private float currentSpeed = 1f;
        private float[] speedOptions = { 0.5f, 1f, 2f, 4f };
        private int currentSpeedIndex = 1;

        private void Start()
        {
            SubscribeToEvents();
            UpdateSpeedDisplay();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void SubscribeToEvents()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnSolChanged += HandleSolChanged;
                GameManager.Instance.OnDayProgressUpdated += HandleDayProgressUpdated;
                GameManager.Instance.OnPauseStateChanged += HandlePauseStateChanged;
            }

            if (SurvivalManager.Instance != null)
            {
                SurvivalManager.Instance.OnPopulationChanged += HandlePopulationChanged;
                SurvivalManager.Instance.OnVitalsChanged += HandleVitalsChanged;
                SurvivalManager.Instance.OnMaxPopulationChanged += HandleMaxPopulationChanged;
            }

            if (pauseButton != null)
                pauseButton.onClick.AddListener(OnPauseClicked);

            if (speedButton != null)
                speedButton.onClick.AddListener(OnSpeedClicked);
        }

        private void UnsubscribeFromEvents()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnSolChanged -= HandleSolChanged;
                GameManager.Instance.OnDayProgressUpdated -= HandleDayProgressUpdated;
                GameManager.Instance.OnPauseStateChanged -= HandlePauseStateChanged;
            }

            if (SurvivalManager.Instance != null)
            {
                SurvivalManager.Instance.OnPopulationChanged -= HandlePopulationChanged;
                SurvivalManager.Instance.OnVitalsChanged -= HandleVitalsChanged;
                SurvivalManager.Instance.OnMaxPopulationChanged -= HandleMaxPopulationChanged;
            }

            if (pauseButton != null)
                pauseButton.onClick.RemoveListener(OnPauseClicked);

            if (speedButton != null)
                speedButton.onClick.RemoveListener(OnSpeedClicked);
        }

        private void Update()
        {
            if (GameManager.Instance != null)
            {
                HandleDayProgressUpdated(GameManager.Instance.DayProgress);
            }
        }

        private void HandleSolChanged(int sol)
        {
            if (solText != null)
                solText.text = "火星日 " + sol;
        }

        private void HandleDayProgressUpdated(float progress)
        {
            if (timeText != null)
            {
                int hours = Mathf.FloorToInt(progress * 24);
                int minutes = Mathf.FloorToInt((progress * 24 - hours) * 60);
                timeText.text = hours.ToString("00") + ":" + minutes.ToString("00");
            }

            if (dayNightIndicator != null)
            {
                dayNightIndicator.color = Color.Lerp(nightColor, dayColor, Mathf.Sin(progress * Mathf.PI));
            }
        }

        private void HandlePauseStateChanged(bool paused)
        {
            if (pauseButtonText != null)
            {
                pauseButtonText.text = paused ? "继续" : "暂停";
            }
        }

        private void HandlePopulationChanged(int population)
        {
            UpdatePopulationDisplay();
        }

        private void HandleMaxPopulationChanged(int maxPop)
        {
            UpdatePopulationDisplay();
        }

        private void UpdatePopulationDisplay()
        {
            if (SurvivalManager.Instance == null) return;

            if (populationText != null)
            {
                populationText.text = SurvivalManager.Instance.CurrentPopulation + " / " + SurvivalManager.Instance.MaxPopulation;
            }
        }

        private void HandleVitalsChanged(float oxygen, float water, float food)
        {
            UpdateVitalBar(oxygenBar, oxygenText, oxygen);
            UpdateVitalBar(waterBar, waterText, water);
            UpdateVitalBar(foodBar, foodText, food);

            if (moraleBar != null && SurvivalManager.Instance != null)
            {
                UpdateVitalBar(moraleBar, moraleText, SurvivalManager.Instance.morale);
            }
        }

        private void UpdateVitalBar(Slider bar, TextMeshProUGUI text, float value)
        {
            if (bar != null)
                bar.value = value / 100f;

            if (text != null)
                text.text = Mathf.FloorToInt(value) + "%";

            if (bar != null && bar.fillRect != null)
            {
                Image fillImage = bar.fillRect.GetComponent<Image>();
                if (fillImage != null)
                {
                    fillImage.color = value > 60 ? goodColor : value > 30 ? warningColor : criticalColor;
                }
            }
        }

        private void OnPauseClicked()
        {
            GameManager.Instance?.TogglePause();
        }

        private void OnSpeedClicked()
        {
            currentSpeedIndex = (currentSpeedIndex + 1) % speedOptions.Length;
            currentSpeed = speedOptions[currentSpeedIndex];
            UpdateSpeedDisplay();

            if (GameManager.Instance != null)
            {
                Time.timeScale = currentSpeed;
            }
        }

        private void UpdateSpeedDisplay()
        {
            if (speedButtonText != null)
            {
                speedButtonText.text = currentSpeed.ToString("F1") + "x";
            }
        }
    }
}
