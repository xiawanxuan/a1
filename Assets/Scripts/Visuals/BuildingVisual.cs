using UnityEngine;
using MarsBase.Buildings;

namespace MarsBase.Visuals
{
    public class BuildingVisual : MonoBehaviour
    {
        [Header("引用")]
        public Building building;
        public MeshRenderer mainRenderer;
        public MeshFilter meshFilter;

        [Header("材质")]
        public Material activeMaterial;
        public Material constructingMaterial;
        public Material disabledMaterial;
        public Material damagedMaterial;

        [Header("动画")]
        public bool animateConstruction = true;
        public float constructionAnimationSpeed = 2f;

        private Vector3 initialScale;

        private void Start()
        {
            initialScale = transform.localScale;

            if (building != null)
            {
                building.OnBuildingStateChanged += HandleStateChanged;
                building.OnBuildingLevelUp += HandleLevelUp;
            }

            UpdateVisualState();
        }

        private void OnDestroy()
        {
            if (building != null)
            {
                building.OnBuildingStateChanged -= HandleStateChanged;
                building.OnBuildingLevelUp -= HandleLevelUp;
            }
        }

        private void Update()
        {
            if (building != null && building.IsConstructing && animateConstruction)
            {
                UpdateConstructionAnimation();
            }
        }

        private void HandleStateChanged(Building b)
        {
            UpdateVisualState();
        }

        private void HandleLevelUp(Building b)
        {
            PlayLevelUpEffect();
        }

        private void UpdateVisualState()
        {
            if (building == null || mainRenderer == null) return;

            Material targetMaterial = building.state switch
            {
                BuildingState.Active => activeMaterial,
                BuildingState.Constructing => constructingMaterial,
                BuildingState.Disabled => disabledMaterial,
                BuildingState.Damaged => damagedMaterial,
                _ => activeMaterial
            };

            if (targetMaterial != null)
            {
                mainRenderer.material = targetMaterial;
            }

            if (building.state == BuildingState.Constructing)
            {
                transform.localScale = initialScale * 0.5f;
            }
            else
            {
                transform.localScale = initialScale;
            }
        }

        private void UpdateConstructionAnimation()
        {
            if (building == null) return;

            float targetScale = Mathf.Lerp(0.5f, 1f, building.ConstructionProgress);
            transform.localScale = Vector3.Lerp(transform.localScale, initialScale * targetScale, Time.deltaTime * constructionAnimationSpeed);
        }

        private void PlayLevelUpEffect()
        {
            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(LevelUpAnimation());
            }
        }

        private System.Collections.IEnumerator LevelUpAnimation()
        {
            float duration = 0.5f;
            float elapsed = 0f;
            Vector3 baseScale = initialScale;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.2f;
                transform.localScale = baseScale * scale;
                yield return null;
            }

            transform.localScale = baseScale;
        }

        public void SetBuilding(Building b)
        {
            if (building != null)
            {
                building.OnBuildingStateChanged -= HandleStateChanged;
                building.OnBuildingLevelUp -= HandleLevelUp;
            }

            building = b;

            if (building != null)
            {
                building.OnBuildingStateChanged += HandleStateChanged;
                building.OnBuildingLevelUp += HandleLevelUp;
            }

            UpdateVisualState();
        }
    }
}
