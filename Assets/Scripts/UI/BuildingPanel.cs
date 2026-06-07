using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MarsBase.Buildings;
using MarsBase.Resources;
using System.Collections.Generic;

namespace MarsBase.UI
{
    public class BuildingPanel : MonoBehaviour
    {
        [Header("分类")]
        public List<BuildingCategory> categories = new List<BuildingCategory>();

        [Header("UI引用")]
        public Transform categoryContainer;
        public GameObject categoryButtonPrefab;
        public Transform buildingContainer;
        public GameObject buildingButtonPrefab;

        [Header("当前状态")]
        public BuildingCategoryType selectedCategory;

        private List<BuildingCategoryButton> categoryButtons = new List<BuildingCategoryButton>();
        private List<BuildingButton> buildingButtons = new List<BuildingButton>();

        private void Start()
        {
            InitializeCategories();
            SelectCategory(selectedCategory);
        }

        private void InitializeCategories()
        {
            if (categoryContainer == null || categoryButtonPrefab == null) return;

            foreach (BuildingCategory category in categories)
            {
                GameObject catObj = Instantiate(categoryButtonPrefab, categoryContainer);
                BuildingCategoryButton catButton = catObj.GetComponent<BuildingCategoryButton>();

                if (catButton != null)
                {
                    catButton.Initialize(category, this);
                    categoryButtons.Add(catButton);
                }
            }
        }

        public void SelectCategory(BuildingCategoryType categoryType)
        {
            selectedCategory = categoryType;

            foreach (BuildingCategoryButton btn in categoryButtons)
            {
                btn.SetSelected(btn.Category.type == categoryType);
            }

            RefreshBuildings();
        }

        private void RefreshBuildings()
        {
            foreach (BuildingButton btn in buildingButtons)
            {
                Destroy(btn.gameObject);
            }
            buildingButtons.Clear();

            BuildingCategory category = categories.Find(c => c.type == selectedCategory);
            if (category == null || buildingContainer == null || buildingButtonPrefab == null)
                return;

            foreach (BuildingType buildingType in category.buildings)
            {
                BuildingData data = BuildingManager.Instance?.GetBuildingData(buildingType);
                if (data == null) continue;

                GameObject buildingObj = Instantiate(buildingButtonPrefab, buildingContainer);
                BuildingButton buildingBtn = buildingObj.GetComponent<BuildingButton>();

                if (buildingBtn != null)
                {
                    buildingBtn.Initialize(data, this);
                    buildingButtons.Add(buildingBtn);
                }
            }
        }

        public void SelectBuilding(BuildingData buildingData)
        {
            if (BuildingManager.Instance != null)
            {
                BuildingManager.Instance.StartBuildMode(buildingData.type);
            }
        }

        public bool CanAfford(BuildingData data)
        {
            if (ResourceManager.Instance == null) return false;
            return ResourceManager.Instance.HasResources(data.buildCost);
        }
    }

    [System.Serializable]
    public class BuildingCategory
    {
        public BuildingCategoryType type;
        public string displayName;
        public Sprite icon;
        public List<BuildingType> buildings = new List<BuildingType>();
    }

    public enum BuildingCategoryType
    {
        Production,
        Processing,
        LifeSupport,
        Storage,
        Special
    }
}
