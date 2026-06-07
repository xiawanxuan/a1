using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MarsBase.Resources;

namespace MarsBase.UI
{
    public class ResourceItemUI : MonoBehaviour
    {
        [Header("UI元素")]
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI amountText;
        public TextMeshProUGUI rateText;
        public Image progressBar;

        [Header("颜色")]
        public Color positiveRateColor = Color.green;
        public Color negativeRateColor = Color.red;
        public Color neutralRateColor = Color.gray;

        private ResourceType resourceType;
        private float currentAmount;
        private float currentCap;

        public void Initialize(ResourceType type)
        {
            resourceType = type;
            if (nameText != null)
                nameText.text = type.GetDisplayName();
        }

        public void UpdateDisplay(float amount, float cap, float rate)
        {
            currentAmount = amount;
            currentCap = cap;

            if (amountText != null)
                amountText.text = FormatNumber(amount) + " / " + FormatNumber(cap);

            if (rateText != null)
            {
                rateText.text = (rate >= 0 ? "+" : "") + rate.ToString("F2") + "/s";
                rateText.color = rate > 0.01f ? positiveRateColor :
                                 rate < -0.01f ? negativeRateColor : neutralRateColor;
            }

            if (progressBar != null && cap > 0)
            {
                progressBar.fillAmount = Mathf.Clamp01(amount / cap);
            }
        }

        private string FormatNumber(float value)
        {
            if (value >= 1000000)
                return (value / 1000000).ToString("F1") + "M";
            if (value >= 1000)
                return (value / 1000).ToString("F1") + "K";
            return Mathf.FloorToInt(value).ToString();
        }
    }
}
