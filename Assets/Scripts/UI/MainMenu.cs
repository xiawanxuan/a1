using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace MarsBase.UI
{
    public class MainMenu : MonoBehaviour
    {
        [Header("面板")]
        public GameObject mainMenuPanel;
        public GameObject settingsPanel;
        public GameObject creditsPanel;

        [Header("按钮")]
        public Button startButton;
        public Button settingsButton;
        public Button creditsButton;
        public Button quitButton;
        public Button backButton;
        public Button creditsBackButton;

        [Header("设置")]
        public TMP_Dropdown difficultyDropdown;
        public Slider volumeSlider;
        public TextMeshProUGUI volumeText;
        public Toggle fullscreenToggle;
        public TMP_Dropdown resolutionDropdown;

        [Header("标题")]
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI subtitleText;

        private void Start()
        {
            InitializeButtons();
            InitializeSettings();
            ShowMainMenu();
        }

        private void InitializeButtons()
        {
            if (startButton != null)
                startButton.onClick.AddListener(OnStartClicked);

            if (settingsButton != null)
                settingsButton.onClick.AddListener(OnSettingsClicked);

            if (creditsButton != null)
                creditsButton.onClick.AddListener(OnCreditsClicked);

            if (quitButton != null)
                quitButton.onClick.AddListener(OnQuitClicked);

            if (backButton != null)
                backButton.onClick.AddListener(OnBackClicked);

            if (creditsBackButton != null)
                creditsBackButton.onClick.AddListener(OnCreditsBackClicked);

            if (volumeSlider != null)
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);

            if (fullscreenToggle != null)
                fullscreenToggle.onValueChanged.AddListener(OnFullscreenToggled);

            if (difficultyDropdown != null)
                difficultyDropdown.onValueChanged.AddListener(OnDifficultyChanged);

            if (resolutionDropdown != null)
                resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
        }

        private void InitializeSettings()
        {
            if (volumeSlider != null)
            {
                volumeSlider.value = PlayerPrefs.GetFloat("MasterVolume", 0.8f);
                OnVolumeChanged(volumeSlider.value);
            }

            if (fullscreenToggle != null)
            {
                fullscreenToggle.isOn = Screen.fullScreen;
            }

            if (resolutionDropdown != null)
            {
                resolutionDropdown.ClearOptions();
                Resolution[] resolutions = Screen.resolutions;
                System.Collections.Generic.List<string> options = new System.Collections.Generic.List<string>();
                int currentResolutionIndex = 0;

                for (int i = 0; i < resolutions.Length; i++)
                {
                    string option = resolutions[i].width + " x " + resolutions[i].height;
                    options.Add(option);

                    if (resolutions[i].width == Screen.currentResolution.width &&
                        resolutions[i].height == Screen.currentResolution.height)
                    {
                        currentResolutionIndex = i;
                    }
                }

                resolutionDropdown.AddOptions(options);
                resolutionDropdown.value = currentResolutionIndex;
                resolutionDropdown.RefreshShownValue();
            }

            if (difficultyDropdown != null)
            {
                difficultyDropdown.value = PlayerPrefs.GetInt("Difficulty", 1);
            }
        }

        public void ShowMainMenu()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);
        }

        public void ShowSettings()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
            if (creditsPanel != null) creditsPanel.SetActive(false);
        }

        public void ShowCredits()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(true);
        }

        private void OnStartClicked()
        {
            SceneManager.LoadScene("GameScene");
        }

        private void OnSettingsClicked()
        {
            ShowSettings();
        }

        private void OnCreditsClicked()
        {
            ShowCredits();
        }

        private void OnQuitClicked()
        {
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }

        private void OnBackClicked()
        {
            ShowMainMenu();
            SaveSettings();
        }

        private void OnCreditsBackClicked()
        {
            ShowMainMenu();
        }

        private void OnVolumeChanged(float value)
        {
            if (volumeText != null)
                volumeText.text = Mathf.RoundToInt(value * 100) + "%";

            AudioListener.volume = value;
        }

        private void OnFullscreenToggled(bool isFullscreen)
        {
            Screen.fullScreen = isFullscreen;
        }

        private void OnDifficultyChanged(int index)
        {
            PlayerPrefs.SetInt("Difficulty", index);
        }

        private void OnResolutionChanged(int index)
        {
            Resolution[] resolutions = Screen.resolutions;
            if (index >= 0 && index < resolutions.Length)
            {
                Screen.SetResolution(resolutions[index].width, resolutions[index].height, Screen.fullScreen);
            }
        }

        private void SaveSettings()
        {
            PlayerPrefs.SetFloat("MasterVolume", AudioListener.volume);
            PlayerPrefs.Save();
        }

        private void OnDestroy()
        {
            if (startButton != null)
                startButton.onClick.RemoveListener(OnStartClicked);
            if (settingsButton != null)
                settingsButton.onClick.RemoveListener(OnSettingsClicked);
            if (creditsButton != null)
                creditsButton.onClick.RemoveListener(OnCreditsClicked);
            if (quitButton != null)
                quitButton.onClick.RemoveListener(OnQuitClicked);
            if (backButton != null)
                backButton.onClick.RemoveListener(OnBackClicked);
            if (creditsBackButton != null)
                creditsBackButton.onClick.RemoveListener(OnCreditsBackClicked);
            if (volumeSlider != null)
                volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
            if (fullscreenToggle != null)
                fullscreenToggle.onValueChanged.RemoveListener(OnFullscreenToggled);
            if (difficultyDropdown != null)
                difficultyDropdown.onValueChanged.RemoveListener(OnDifficultyChanged);
            if (resolutionDropdown != null)
                resolutionDropdown.onValueChanged.RemoveListener(OnResolutionChanged);
        }
    }
}
