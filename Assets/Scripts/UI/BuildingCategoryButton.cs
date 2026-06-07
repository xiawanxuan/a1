using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MarsBase.UI
{
    public class BuildingCategoryButton : MonoBehaviour
    {
        [Header("UI元素")]
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public Button button;
        public Image background;

        [Header("颜色")]
        public Color selectedColor = new Color(0.8f, 0.4f, 0.2f);
        public Color normalColor = new Color(0.3f, 0.3f, 0.3f);

        public BuildingCategory Category { get; private set; }
        private BuildingPanel panel;

        public void Initialize(BuildingCategory category, BuildingPanel owner)
        {
            Category = category;
            panel = owner;

            if (nameText != null)
                nameText.text = category.displayName;

            if (iconImage != null)
                iconImage.sprite = category.icon;

            if (button != null)
                button.onClick.AddListener(OnClicked);
        }

        private void OnClicked()
        {
            if (panel != null)
            {
                panel.SelectCategory(Category.type);
            }
        }

        public void SetSelected(bool selected)
        {
            if (background != null)
            {
                background.color = selected ? selectedColor : normalColor;
            }
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(OnClicked);
        }
    }
}
