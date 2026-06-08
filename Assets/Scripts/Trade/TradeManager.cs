using System.Collections.Generic;
using UnityEngine;
using MarsBase.Resources;
using MarsBase.Settings;

namespace MarsBase.Trade
{
    public class TradeManager : MonoBehaviour
    {
        public static TradeManager Instance { get; private set; }

        [Header("市场设置")]
        public float priceUpdateInterval = 30f;
        public float priceVolatility = 0.1f;
        public float minPriceMultiplier = 0.5f;
        public float maxPriceMultiplier = 2f;
        public float tradeTaxRate = 0.05f;

        private Dictionary<ResourceType, float> basePrices = new Dictionary<ResourceType, float>();
        private Dictionary<ResourceType, float> currentPrices = new Dictionary<ResourceType, float>();
        private Dictionary<ResourceType, float> priceTrends = new Dictionary<ResourceType, float>();

        private float priceUpdateTimer = 0f;
        private bool isMarketOpen = true;

        public System.Action<ResourceType, float> OnPriceChanged;
        public System.Action OnMarketUpdated;
        public System.Action<ResourceType, int, float, bool> OnTradeExecuted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializePrices();
        }

        private void OnDestroy()
        {
            OnPriceChanged = null;
            OnMarketUpdated = null;
            OnTradeExecuted = null;

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (Core.GameManager.Instance != null && Core.GameManager.Instance.IsPaused)
                return;

            if (!isMarketOpen) return;

            priceUpdateTimer += Time.deltaTime;
            if (priceUpdateTimer >= priceUpdateInterval)
            {
                priceUpdateTimer = 0f;
                UpdatePrices();
            }
        }

        private void InitializePrices()
        {
            basePrices[ResourceType.IronOre] = 5f;
            basePrices[ResourceType.CopperOre] = 8f;
            basePrices[ResourceType.Silica] = 3f;
            basePrices[ResourceType.Ice] = 6f;
            basePrices[ResourceType.RareEarth] = 25f;
            basePrices[ResourceType.IronIngot] = 12f;
            basePrices[ResourceType.CopperIngot] = 18f;
            basePrices[ResourceType.Glass] = 10f;
            basePrices[ResourceType.Water] = 15f;
            basePrices[ResourceType.Oxygen] = 20f;
            basePrices[ResourceType.Food] = 25f;
            basePrices[ResourceType.Energy] = 2f;
            basePrices[ResourceType.BuildingMaterials] = 20f;
            basePrices[ResourceType.Electronics] = 40f;

            foreach (ResourceType type in basePrices.Keys)
            {
                currentPrices[type] = basePrices[type];
                priceTrends[type] = 0f;
            }
        }

        private void UpdatePrices()
        {
            foreach (ResourceType type in basePrices.Keys)
            {
                float basePrice = basePrices[type];
                float currentPrice = currentPrices[type];
                float trend = priceTrends[type];

                float randomChange = Random.Range(-priceVolatility, priceVolatility);
                trend += randomChange * 0.3f;
                trend = Mathf.Clamp(trend, -priceVolatility, priceVolatility);

                float priceRatio = currentPrice / basePrice;
                float meanReversion = (1f - priceRatio) * 0.1f;
                trend += meanReversion;

                float newPrice = currentPrice * (1f + trend);
                newPrice = Mathf.Clamp(newPrice, basePrice * minPriceMultiplier, basePrice * maxPriceMultiplier);

                if (Mathf.Abs(newPrice - currentPrice) > 0.01f)
                {
                    currentPrices[type] = newPrice;
                    priceTrends[type] = trend;
                    OnPriceChanged?.Invoke(type, newPrice);
                }
            }

            OnMarketUpdated?.Invoke();
        }

        public float GetBasePrice(ResourceType type)
        {
            basePrices.TryGetValue(type, out float price);
            return price;
        }

        public float GetCurrentPrice(ResourceType type, bool isBuying)
        {
            currentPrices.TryGetValue(type, out float price);

            if (DifficultyManager.Instance != null)
            {
                price = DifficultyManager.Instance.AdjustTradePrice(price, isBuying);
            }

            if (isBuying)
            {
                price *= (1f + tradeTaxRate);
            }
            else
            {
                price *= (1f - tradeTaxRate);
            }

            return Mathf.Max(0.01f, price);
        }

        public float GetCurrentPrice(ResourceType type, bool isBuying, float relationMultiplier)
        {
            float price = GetCurrentPrice(type, isBuying);

            if (isBuying)
            {
                price /= relationMultiplier;
            }
            else
            {
                price *= relationMultiplier;
            }

            return Mathf.Max(0.01f, price);
        }

        public bool CanBuy(ResourceType type, int amount)
        {
            if (ResourceManager.Instance == null) return false;
            if (amount <= 0) return false;
            if (!isMarketOpen) return false;

            float totalCost = GetCurrentPrice(type, true) * amount;
            return ResourceManager.Instance.HasResource(ResourceType.Credits, totalCost);
        }

        public bool CanSell(ResourceType type, int amount)
        {
            if (ResourceManager.Instance == null) return false;
            if (amount <= 0) return false;
            if (!isMarketOpen) return false;

            return ResourceManager.Instance.HasResource(type, amount);
        }

        public bool BuyResource(ResourceType type, int amount)
        {
            if (!CanBuy(type, amount)) return false;
            if (ResourceManager.Instance == null) return false;

            float totalCost = GetCurrentPrice(type, true) * amount;

            if (!ResourceManager.Instance.SpendResource(ResourceType.Credits, totalCost))
                return false;

            ResourceManager.Instance.AddResource(type, amount);
            OnTradeExecuted?.Invoke(type, amount, totalCost, true);

            float demandEffect = amount * 0.001f;
            priceTrends[type] += demandEffect;

            return true;
        }

        public bool SellResource(ResourceType type, int amount)
        {
            if (!CanSell(type, amount)) return false;
            if (ResourceManager.Instance == null) return false;

            float totalRevenue = GetCurrentPrice(type, false) * amount;

            if (!ResourceManager.Instance.SpendResource(type, amount))
                return false;

            ResourceManager.Instance.AddResource(ResourceType.Credits, totalRevenue);
            OnTradeExecuted?.Invoke(type, amount, totalRevenue, false);

            float supplyEffect = amount * 0.001f;
            priceTrends[type] -= supplyEffect;

            return true;
        }

        public bool TradeResources(
            ResourceType giveType, int giveAmount,
            ResourceType receiveType, int receiveAmount)
        {
            if (ResourceManager.Instance == null) return false;
            if (giveAmount <= 0 || receiveAmount <= 0) return false;
            if (!ResourceManager.Instance.HasResource(giveType, giveAmount)) return false;

            ResourceManager.Instance.SpendResource(giveType, giveAmount);
            ResourceManager.Instance.AddResource(receiveType, receiveAmount);

            OnTradeExecuted?.Invoke(receiveType, receiveAmount, giveAmount, true);
            OnTradeExecuted?.Invoke(giveType, giveAmount, receiveAmount, false);

            return true;
        }

        public Dictionary<ResourceType, float> GetAllPrices()
        {
            Dictionary<ResourceType, float> prices = new Dictionary<ResourceType, float>();
            foreach (var kvp in currentPrices)
            {
                prices[kvp.Key] = kvp.Value;
            }
            return prices;
        }

        public float GetPriceChangePercent(ResourceType type)
        {
            if (!basePrices.ContainsKey(type) || !currentPrices.ContainsKey(type))
                return 0f;

            return (currentPrices[type] - basePrices[type]) / basePrices[type] * 100f;
        }

        public bool IsMarketOpen => isMarketOpen;

        public void SetMarketOpen(bool open)
        {
            isMarketOpen = open;
        }

        public void ForcePriceUpdate()
        {
            UpdatePrices();
        }

        public void ResetPrices()
        {
            foreach (ResourceType type in basePrices.Keys)
            {
                currentPrices[type] = basePrices[type];
                priceTrends[type] = 0f;
                OnPriceChanged?.Invoke(type, currentPrices[type]);
            }
            OnMarketUpdated?.Invoke();
        }
    }
}
