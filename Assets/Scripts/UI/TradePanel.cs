using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MarsBase.Resources;
using MarsBase.Trade;

namespace MarsBase.UI
{
    public class TradePanel : MonoBehaviour
    {
        [Header("UI元素")]
        public GameObject panel;
        public Button closeButton;
        public Transform tradeItemContainer;
        public GameObject tradeItemPrefab;

        [Header("资源显示")]
        public Text creditsText;

        [Header("交易设置")]
        public Slider amountSlider;
        public InputField amountInput;
        public Text amountText;
        public Text totalPriceText;
        public Button buyButton;
        public Button sellButton;
        public Text buyButtonText;
        public Text sellButtonText;

        private ResourceType selectedResource = ResourceType.IronOre;
        private int selectedAmount = 10;
        private List<TradeItemUI> tradeItems = new List<TradeItemUI>();
        private bool isBuyMode = true;

        private void Start()
        {
            InitializePanel();
            SubscribeToEvents();
            RefreshPanel();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void InitializePanel()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Hide);
            }

            if (amountSlider != null)
            {
                amountSlider.minValue = 1;
                amountSlider.maxValue = 100;
                amountSlider.value = selectedAmount;
                amountSlider.onValueChanged.AddListener(HandleSliderChanged);
            }

            if (amountInput != null)
            {
                amountInput.text = selectedAmount.ToString();
                amountInput.onEndEdit.AddListener(HandleInputChanged);
            }

            if (buyButton != null)
            {
                buyButton.onClick.AddListener(HandleBuyClicked);
            }

            if (sellButton != null)
            {
                sellButton.onClick.AddListener(HandleSellClicked);
            }

            CreateTradeItems();
        }

        private void SubscribeToEvents()
        {
            if (TradeManager.Instance != null)
            {
                TradeManager.Instance.OnPriceChanged += HandlePriceChanged;
                TradeManager.Instance.OnMarketUpdated += HandleMarketUpdated;
                TradeManager.Instance.OnTradeExecuted += HandleTradeExecuted;
            }

            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.OnResourcesUpdated += HandleResourcesUpdated;
            }
        }

        private void UnsubscribeFromEvents()
        {
            if (TradeManager.Instance != null)
            {
                TradeManager.Instance.OnPriceChanged -= HandlePriceChanged;
                TradeManager.Instance.OnMarketUpdated -= HandleMarketUpdated;
                TradeManager.Instance.OnTradeExecuted -= HandleTradeExecuted;
            }

            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.OnResourcesUpdated -= HandleResourcesUpdated;
            }
        }

        private void CreateTradeItems()
        {
            if (tradeItemContainer == null || tradeItemPrefab == null) return;

            foreach (Transform child in tradeItemContainer)
            {
                Destroy(child.gameObject);
            }
            tradeItems.Clear();

            ResourceType[] tradableResources = {
                ResourceType.IronOre,
                ResourceType.CopperOre,
                ResourceType.Silica,
                ResourceType.Ice,
                ResourceType.RareEarth,
                ResourceType.IronIngot,
                ResourceType.CopperIngot,
                ResourceType.Glass,
                ResourceType.Water,
                ResourceType.Oxygen,
                ResourceType.Food,
                ResourceType.BuildingMaterials,
                ResourceType.Electronics
            };

            foreach (ResourceType type in tradableResources)
            {
                GameObject itemObj = Instantiate(tradeItemPrefab, tradeItemContainer);
                TradeItemUI itemUI = itemObj.GetComponent<TradeItemUI>();
                if (itemUI != null)
                {
                    itemUI.Initialize(type, SelectResource);
                    tradeItems.Add(itemUI);
                }
            }

            if (tradeItems.Count > 0)
            {
                SelectResource(tradableResources[0]);
            }
        }

        public void Show()
        {
            if (panel != null)
            {
                panel.SetActive(true);
            }
            RefreshPanel();
        }

        public void Hide()
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        public void Toggle()
        {
            if (panel != null && panel.activeSelf)
            {
                Hide();
            }
            else
            {
                Show();
            }
        }

        private void RefreshPanel()
        {
            UpdateCreditsDisplay();
            UpdateTradeItems();
            UpdateSelectionDisplay();
            UpdateTradeButtons();
        }

        private void UpdateCreditsDisplay()
        {
            if (creditsText != null && ResourceManager.Instance != null)
            {
                float credits = ResourceManager.Instance.GetResource(ResourceType.Credits);
                creditsText.text = $"信用点: {credits:F0}";
            }
        }

        private void UpdateTradeItems()
        {
            foreach (TradeItemUI item in tradeItems)
            {
                item?.UpdateDisplay();
            }
        }

        private void SelectResource(ResourceType type)
        {
            selectedResource = type;

            foreach (TradeItemUI item in tradeItems)
            {
                item?.SetSelected(item.ResourceType == type);
            }

            UpdateSelectionDisplay();
            UpdateTradeButtons();
        }

        private void HandleSliderChanged(float value)
        {
            selectedAmount = Mathf.RoundToInt(value);
            if (amountInput != null)
            {
                amountInput.text = selectedAmount.ToString();
            }
            UpdateSelectionDisplay();
            UpdateTradeButtons();
        }

        private void HandleInputChanged(string input)
        {
            if (int.TryParse(input, out int amount))
            {
                selectedAmount = Mathf.Clamp(amount, 1, 1000);
                if (amountSlider != null)
                {
                    amountSlider.value = Mathf.Clamp(selectedAmount, amountSlider.minValue, amountSlider.maxValue);
                }
                UpdateSelectionDisplay();
                UpdateTradeButtons();
            }
        }

        private void UpdateSelectionDisplay()
        {
            if (amountText != null)
            {
                amountText.text = $"数量: {selectedAmount}";
            }

            if (totalPriceText != null && TradeManager.Instance != null)
            {
                float price = TradeManager.Instance.GetCurrentPrice(selectedResource, isBuyMode);
                float total = price * selectedAmount;
                totalPriceText.text = $"总价: {total:F1} 信用点";
            }
        }

        private void UpdateTradeButtons()
        {
            if (TradeManager.Instance == null) return;

            bool canBuy = TradeManager.Instance.CanBuy(selectedResource, selectedAmount);
            bool canSell = TradeManager.Instance.CanSell(selectedResource, selectedAmount);

            if (buyButton != null)
            {
                buyButton.interactable = canBuy;
            }

            if (sellButton != null)
            {
                sellButton.interactable = canSell;
            }
        }

        private void HandleBuyClicked()
        {
            if (TradeManager.Instance == null) return;

            isBuyMode = true;
            if (TradeManager.Instance.BuyResource(selectedResource, selectedAmount))
            {
                RefreshPanel();
            }
        }

        private void HandleSellClicked()
        {
            if (TradeManager.Instance == null) return;

            isBuyMode = false;
            if (TradeManager.Instance.SellResource(selectedResource, selectedAmount))
            {
                RefreshPanel();
            }
        }

        private void HandlePriceChanged(ResourceType type, float price)
        {
            foreach (TradeItemUI item in tradeItems)
            {
                if (item != null && item.ResourceType == type)
                {
                    item.UpdateDisplay();
                    break;
                }
            }

            if (type == selectedResource)
            {
                UpdateSelectionDisplay();
            }
        }

        private void HandleMarketUpdated()
        {
            UpdateTradeItems();
            UpdateSelectionDisplay();
        }

        private void HandleTradeExecuted(ResourceType type, int amount, float price, bool isBuy)
        {
            UpdateCreditsDisplay();
            UpdateTradeItems();
        }

        private void HandleResourcesUpdated()
        {
            UpdateCreditsDisplay();
            UpdateTradeItems();
            UpdateTradeButtons();
        }
    }

    public class TradeItemUI : MonoBehaviour
    {
        public ResourceType ResourceType { get; private set; }

        [Header("UI元素")]
        public Image iconImage;
        public Text nameText;
        public Text priceText;
        public Text changeText;
        public Text ownedText;
        public Image backgroundImage;

        public Color selectedColor = new Color(0.3f, 0.5f, 0.8f, 0.5f);
        public Color normalColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);

        private System.Action<ResourceType> onSelected;

        public void Initialize(ResourceType type, System.Action<ResourceType> callback)
        {
            ResourceType = type;
            onSelected = callback;

            if (nameText != null)
            {
                nameText.text = type.GetDisplayName();
            }

            Button button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(HandleClick);
            }

            UpdateDisplay();
        }

        public void UpdateDisplay()
        {
            if (priceText != null && Trade.TradeManager.Instance != null)
            {
                float price = Trade.TradeManager.Instance.GetCurrentPrice(ResourceType, true);
                priceText.text = $"{price:F1}";
            }

            if (changeText != null && Trade.TradeManager.Instance != null)
            {
                float change = Trade.TradeManager.Instance.GetPriceChangePercent(ResourceType);
                changeText.text = change >= 0 ? $"+{change:F1}%" : $"{change:F1}%";
                changeText.color = change >= 0 ? Color.green : Color.red;
            }

            if (ownedText != null && ResourceManager.Instance != null)
            {
                float owned = ResourceManager.Instance.GetResource(ResourceType);
                ownedText.text = $"{owned:F0}";
            }
        }

        public void SetSelected(bool selected)
        {
            if (backgroundImage != null)
            {
                backgroundImage.color = selected ? selectedColor : normalColor;
            }
        }

        private void HandleClick()
        {
            onSelected?.Invoke(ResourceType);
        }
    }
}
