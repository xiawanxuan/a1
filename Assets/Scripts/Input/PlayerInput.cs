using UnityEngine;
using MarsBase.Buildings;
using MarsBase.Terrain;

namespace MarsBase.Input
{
    public class PlayerInput : MonoBehaviour
    {
        public static PlayerInput Instance { get; private set; }

        [Header("引用")]
        public Camera mainCamera;
        public TerrainGenerator terrain;
        public LayerMask groundLayer;

        [Header("选择")]
        public Building selectedBuilding;
        public GameObject selectionIndicator;

        private RaycastHit hit;
        private bool isPointerOverUI = false;

        public System.Action<Building> OnBuildingSelected;
        public System.Action OnDeselected;
        public System.Action<Vector3> OnGroundClicked;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            OnBuildingSelected = null;
            OnDeselected = null;
            OnGroundClicked = null;

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            if (mainCamera == null)
                mainCamera = Camera.main;
        }

        private void Update()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                isPointerOverUI = UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            }

            if (isPointerOverUI) return;

            HandleBuildMode();
            HandleSelection();
            HandleShortcuts();
        }

        private void HandleBuildMode()
        {
            if (BuildingManager.Instance == null || !BuildingManager.Instance.IsInBuildMode)
                return;

            Vector3 groundPos;
            if (GetGroundPosition(out groundPos))
            {
                BuildingManager.Instance.UpdatePlacement(groundPos);
            }

            if (Input.GetMouseButtonDown(0))
            {
                if (BuildingManager.Instance.PlaceBuildingAt(groundPos))
                {
                }
            }

            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                BuildingManager.Instance.CancelBuildMode();
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                BuildingManager.Instance.RotatePlacement();
            }
        }

        private void HandleSelection()
        {
            if (BuildingManager.Instance != null && BuildingManager.Instance.IsInBuildMode)
                return;

            if (Input.GetMouseButtonDown(0))
            {
                TrySelectBuilding();
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                DeselectBuilding();
            }

            UpdateSelectionIndicator();
        }

        private void HandleShortcuts()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (Core.GameManager.Instance != null)
                {
                    Core.GameManager.Instance.TogglePause();
                }
            }

            if (Input.GetKeyDown(KeyCode.Delete) && selectedBuilding != null)
            {
                BuildingManager.Instance?.DemolishBuilding(selectedBuilding);
                DeselectBuilding();
            }

            if (Input.GetKeyDown(KeyCode.U) && selectedBuilding != null)
            {
                BuildingManager.Instance?.UpgradeBuilding(selectedBuilding);
            }
        }

        private bool GetGroundPosition(out Vector3 position)
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

            if (Physics.Raycast(ray, out hit, Mathf.Infinity, groundLayer))
            {
                position = hit.point;
                return true;
            }

            if (terrain != null)
            {
                Plane plane = new Plane(Vector3.up, Vector3.zero);
                float enter;
                if (plane.Raycast(ray, out enter))
                {
                    Vector3 planePoint = ray.GetPoint(enter);
                    float height = terrain.GetHeightAt(planePoint);
                    position = new Vector3(planePoint.x, height, planePoint.z);
                    return true;
                }
            }

            position = Vector3.zero;
            return false;
        }

        private void TrySelectBuilding()
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit[] hits = Physics.RaycastAll(ray);

            Building clickedBuilding = null;

            foreach (RaycastHit h in hits)
            {
                Building b = h.collider.GetComponentInParent<Building>();
                if (b != null)
                {
                    clickedBuilding = b;
                    break;
                }
            }

            if (clickedBuilding != null)
            {
                SelectBuilding(clickedBuilding);
            }
            else
            {
                DeselectBuilding();

                Vector3 groundPos;
                if (GetGroundPosition(out groundPos))
                {
                    OnGroundClicked?.Invoke(groundPos);
                }
            }
        }

        public void SelectBuilding(Building building)
        {
            selectedBuilding = building;
            OnBuildingSelected?.Invoke(building);
            UpdateSelectionIndicator();
        }

        public void DeselectBuilding()
        {
            selectedBuilding = null;
            OnDeselected?.Invoke();
            UpdateSelectionIndicator();
        }

        private void UpdateSelectionIndicator()
        {
            if (selectionIndicator == null) return;

            if (selectedBuilding != null)
            {
                selectionIndicator.SetActive(true);
                Bounds bounds = selectedBuilding.GetWorldBounds();
                selectionIndicator.transform.position = bounds.center;
                selectionIndicator.transform.localScale = bounds.size;
            }
            else
            {
                selectionIndicator.SetActive(false);
            }
        }

        public Vector3 GetMouseWorldPosition()
        {
            Vector3 groundPos;
            GetGroundPosition(out groundPos);
            return groundPos;
        }

        public bool IsMouseOverUI()
        {
            return isPointerOverUI;
        }
    }
}
