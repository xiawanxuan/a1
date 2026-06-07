using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MarsBase.Resources;

namespace MarsBase.UI
{
    public class ResourceRowUI : MonoBehaviour
    {
        [Header("UI元素")]
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI amountText;

        [Header("颜色")]
        public Color productionColor = Color.green;
        public Color consumptionColor = Color.red;

        private ResourceType resourceType;
        private float amount;

        public void Initialize(ResourceType type, float amt, bool isProduction)
        {
            resourceType = type;
            amount = amt;

            if (nameText != null)
                nameText.text = type.GetDisplayName();

            if (amountText != null)
            {
                amountText.text = (isProduction ? "+" : "-") + amt.ToString("F2") + "/s";
                amountText.color = isProduction ? productionColor : consumptionColor;
            }
        }
    }
}
