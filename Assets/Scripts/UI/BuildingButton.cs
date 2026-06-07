using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MarsBase.Buildings;
using MarsBase.Resources;
using System.Collections.Generic;

namespace MarsBase.UI
{
    public class BuildingButton : MonoBehaviour
    {
        [Header("UI元素")]
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI costText;
        public Button button;
        public GameObject cannotAffordOverlay;

        public BuildingData Data { get; private set; }
        private BuildingPanel panel;

        public void Initialize(BuildingData data, BuildingPanel owner)
        {
            Data = data;
            panel = owner;

            if (nameText != null)
                nameText.text = data.displayName;

            if (iconImage != null)
                iconImage.sprite = data.icon;

            if (costText != null)
            {
                costText.text = GetCostText();
            }

            if (button != null)
                button.onClick.AddListener(OnClicked);

            UpdateAffordability();
        }

        private string GetCostText()
        {
            if (Data.buildCost.Count == 0) return "免费";

            string costs = "";
            foreach (ResourceAmount cost in Data.buildCost)
            {
                costs += cost.type.GetDisplayName() + ": " + cost.amount + "\n";
            }
            return costs.TrimEnd('\n');
        }

        private void UpdateAffordability()
        {
            if (panel == null || cannotAffordOverlay == null) return;
            cannotAffordOverlay.SetActive(!panel.CanAfford(Data));
        }

        private void OnClicked()
        {
            if (panel != null && panel.CanAfford(Data))
            {
                panel.SelectBuilding(Data);
            }
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(OnClicked);
        }
    }
}
