using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MarsBase.Buildings;
using MarsBase.Resources;
using MarsBase.Input;

namespace MarsBase.UI
{
    public class BuildingInfoPanel : MonoBehaviour
    {
        [Header("UI引用")]
        public GameObject panelObject;
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI levelText;
        public TextMeshProUGUI descriptionText;
        public TextMeshProUGUI statusText;

        [Header("生产/消耗")]
        public Transform productionContainer;
        public Transform consumptionContainer;
        public GameObject resourceRowPrefab;

        [Header("按钮")]
        public Button upgradeButton;
        public TextMeshProUGUI upgradeButtonText;
        public Button demolishButton;
        public Button closeButton;

        [Header("建造进度")]
        public GameObject constructionProgressGroup;
        public Slider constructionProgressSlider;
        public TextMeshProUGUI constructionProgressText;

        private Building selectedBuilding;

        private void Start()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(OnCloseClicked);

            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(OnUpgradeClicked);

            if (demolishButton != null)
                demolishButton.onClick.AddListener(OnDemolishClicked);

            if (PlayerInput.Instance != null)
            {
                PlayerInput.Instance.OnBuildingSelected += HandleBuildingSelected;
                PlayerInput.Instance.OnDeselected += HandleDeselected;
            }

            HidePanel();
        }

        private void OnDestroy()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(OnCloseClicked);

            if (upgradeButton != null)
                upgradeButton.onClick.RemoveListener(OnUpgradeClicked);

            if (demolishButton != null)
                demolishButton.onClick.RemoveListener(OnDemolishClicked);

            if (PlayerInput.Instance != null)
            {
                PlayerInput.Instance.OnBuildingSelected -= HandleBuildingSelected;
                PlayerInput.Instance.OnDeselected -= HandleDeselected;
            }
        }

        private void Update()
        {
            if (selectedBuilding == null || selectedBuilding.gameObject == null)
            {
                if (selectedBuilding != null)
                {
                    HandleDeselected();
                }
                return;
            }

            if (selectedBuilding.IsConstructing)
            {
                UpdateConstructionProgress();
            }
        }

        private void HandleBuildingSelected(Building building)
        {
            selectedBuilding = building;
            ShowPanel();
            UpdateDisplay();
        }

        private void HandleDeselected()
        {
            selectedBuilding = null;
            HidePanel();
        }

        public void ShowPanel()
        {
            if (panelObject != null)
                panelObject.SetActive(true);
        }

        public void HidePanel()
        {
            if (panelObject != null)
                panelObject.SetActive(false);
        }

        private void UpdateDisplay()
        {
            if (selectedBuilding == null) return;
            if (selectedBuilding.data == null) return;

            BuildingData data = selectedBuilding.data;

            if (iconImage != null)
                iconImage.sprite = data.icon;

            if (nameText != null)
                nameText.text = data.displayName;

            if (levelText != null)
                levelText.text = "等级 " + selectedBuilding.currentLevel + " / " + data.maxLevel;

            if (descriptionText != null)
                descriptionText.text = data.description;

            if (statusText != null)
                statusText.text = GetStatusText();

            UpdateProductionDisplay();
            UpdateUpgradeButton();
            UpdateConstructionDisplay();
        }

        private string GetStatusText()
        {
            if (selectedBuilding == null) return "未知";
            return selectedBuilding.state switch
            {
                BuildingState.Active => "运行中",
                BuildingState.Constructing => "建造中",
                BuildingState.Disabled => "已停用",
                BuildingState.Damaged => "已损坏",
                BuildingState.Placing => "放置中",
                _ => "未知"
            };
        }

        private void UpdateProductionDisplay()
        {
            ClearContainer(productionContainer);
            ClearContainer(consumptionContainer);

            if (resourceRowPrefab == null) return;

            foreach (ResourceAmount prod in selectedBuilding.GetProduction())
            {
                GameObject row = Instantiate(resourceRowPrefab, productionContainer);
                ResourceRowUI rowUI = row.GetComponent<ResourceRowUI>();
                if (rowUI != null)
                {
                    rowUI.Initialize(prod.type, prod.amount, true);
                }
            }

            foreach (ResourceAmount cons in selectedBuilding.GetConsumption())
            {
                GameObject row = Instantiate(resourceRowPrefab, consumptionContainer);
                ResourceRowUI rowUI = row.GetComponent<ResourceRowUI>();
                if (rowUI != null)
                {
                    rowUI.Initialize(cons.type, cons.amount, false);
                }
            }

            if (selectedBuilding.GetEnergyProduction() > 0.01f)
            {
                GameObject row = Instantiate(resourceRowPrefab, productionContainer);
                ResourceRowUI rowUI = row.GetComponent<ResourceRowUI>();
                if (rowUI != null)
                {
                    rowUI.Initialize(ResourceType.Energy, selectedBuilding.GetEnergyProduction(), true);
                }
            }

            if (selectedBuilding.GetEnergyConsumption() > 0.01f)
            {
                GameObject row = Instantiate(resourceRowPrefab, consumptionContainer);
                ResourceRowUI rowUI = row.GetComponent<ResourceRowUI>();
                if (rowUI != null)
                {
                    rowUI.Initialize(ResourceType.Energy, selectedBuilding.GetEnergyConsumption(), false);
                }
            }
        }

        private void ClearContainer(Transform container)
        {
            if (container == null) return;
            foreach (Transform child in container)
            {
                Destroy(child.gameObject);
            }
        }

        private void UpdateUpgradeButton()
        {
            if (upgradeButton == null) return;
            if (selectedBuilding == null || selectedBuilding.data == null) return;

            bool canUpgrade = selectedBuilding.CanUpgrade() && selectedBuilding.IsActive;
            upgradeButton.interactable = canUpgrade;

            if (upgradeButtonText != null)
            {
                if (selectedBuilding.currentLevel >= selectedBuilding.data.maxLevel)
                {
                    upgradeButtonText.text = "已满级";
                }
                else if (!selectedBuilding.IsActive)
                {
                    upgradeButtonText.text = "建造中...";
                }
                else
                {
                    upgradeButtonText.text = "升级";
                }
            }
        }

        private void UpdateConstructionDisplay()
        {
            if (constructionProgressGroup == null) return;

            constructionProgressGroup.SetActive(selectedBuilding.IsConstructing);
            UpdateConstructionProgress();
        }

        private void UpdateConstructionProgress()
        {
            if (!selectedBuilding.IsConstructing) return;
            if (constructionProgressSlider != null)
                constructionProgressSlider.value = selectedBuilding.ConstructionProgress;
            if (constructionProgressText != null)
                constructionProgressText.text = Mathf.FloorToInt(selectedBuilding.ConstructionProgress * 100) + "%";
        }

        private void OnCloseClicked()
        {
            if (PlayerInput.Instance != null)
            {
                PlayerInput.Instance.DeselectBuilding();
            }
        }

        private void OnUpgradeClicked()
        {
            if (selectedBuilding == null) return;
            BuildingManager.Instance?.UpgradeBuilding(selectedBuilding);
            UpdateDisplay();
        }

        private void OnDemolishClicked()
        {
            if (selectedBuilding == null) return;
            BuildingManager.Instance?.DemolishBuilding(selectedBuilding);

            if (PlayerInput.Instance != null)
            {
                PlayerInput.Instance.DeselectBuilding();
            }
        }
    }
}
