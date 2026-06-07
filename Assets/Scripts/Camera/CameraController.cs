using UnityEngine;

namespace MarsBase.Camera
{
    public class CameraController : MonoBehaviour
    {
        [Header("移动设置")]
        public float moveSpeed = 50f;
        public float boostMultiplier = 2f;
        public float smoothTime = 0.1f;

        [Header("边界")]
        public float minX = -100f;
        public float maxX = 100f;
        public float minZ = -100f;
        public float maxZ = 100f;

        [Header("高度设置")]
        public float minHeight = 10f;
        public float maxHeight = 80f;
        public float scrollSpeed = 20f;

        [Header("旋转设置")]
        public float rotationSpeed = 2f;
        public float minPitch = 30f;
        public float maxPitch = 80f;

        [Header("当前状态")]
        public float currentHeight = 40f;
        public float currentPitch = 45f;
        public float currentYaw = 45f;

        private Vector3 targetPosition;
        private Vector3 currentVelocity;
        private bool isDragging = false;
        private Vector3 lastMousePosition;

        public static CameraController Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            targetPosition = transform.position;
        }

        private void Start()
        {
            UpdateCameraRotation();
        }

        private void Update()
        {
            HandleMovement();
            HandleScroll();
            HandleRotation();
            UpdatePosition();
        }

        private void HandleMovement()
        {
            float speed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) ? boostMultiplier : 1f);
            speed *= currentHeight / 40f;

            Vector3 moveDirection = Vector3.zero;

            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
                moveDirection += Vector3.forward;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
                moveDirection += Vector3.back;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
                moveDirection += Vector3.left;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
                moveDirection += Vector3.right;

            if (moveDirection != Vector3.zero)
            {
                Quaternion rotation = Quaternion.Euler(0, currentYaw, 0);
                Vector3 worldMove = rotation * moveDirection.normalized;
                worldMove.y = 0;
                targetPosition += worldMove * speed * Time.deltaTime;

                targetPosition.x = Mathf.Clamp(targetPosition.x, minX, maxX);
                targetPosition.z = Mathf.Clamp(targetPosition.z, minZ, maxZ);
            }
        }

        private void HandleScroll()
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.01f)
            {
                currentHeight -= scroll * scrollSpeed;
                currentHeight = Mathf.Clamp(currentHeight, minHeight, maxHeight);
            }
        }

        private void HandleRotation()
        {
            if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {
                isDragging = true;
                lastMousePosition = Input.mousePosition;
            }

            if (Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2))
            {
                isDragging = false;
            }

            if (isDragging)
            {
                Vector3 delta = Input.mousePosition - lastMousePosition;

                if (Input.GetMouseButton(1))
                {
                    currentYaw += delta.x * rotationSpeed;
                    currentPitch -= delta.y * rotationSpeed;
                    currentPitch = Mathf.Clamp(currentPitch, minPitch, maxPitch);
                }
                else if (Input.GetMouseButton(2))
                {
                    Quaternion rotation = Quaternion.Euler(0, currentYaw, 0);
                    Vector3 panMove = rotation * new Vector3(-delta.x, 0, -delta.y) * 0.05f;
                    targetPosition += panMove;

                    targetPosition.x = Mathf.Clamp(targetPosition.x, minX, maxX);
                    targetPosition.z = Mathf.Clamp(targetPosition.z, minZ, maxZ);
                }

                lastMousePosition = Input.mousePosition;
            }

            if (Input.GetKey(KeyCode.Q))
            {
                currentYaw -= rotationSpeed * 30f * Time.deltaTime;
            }
            if (Input.GetKey(KeyCode.E))
            {
                currentYaw += rotationSpeed * 30f * Time.deltaTime;
            }
        }

        private void UpdatePosition()
        {
            Vector3 heightOffset = Vector3.up * currentHeight;
            Vector3 cameraOffset = Quaternion.Euler(currentPitch, currentYaw, 0) * Vector3.back * (currentHeight * 0.8f);
            Vector3 desiredPos = targetPosition + heightOffset + cameraOffset;

            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref currentVelocity, smoothTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(targetPosition + heightOffset - transform.position), Time.deltaTime * 10f);
        }

        private void UpdateCameraRotation()
        {
            Vector3 heightOffset = Vector3.up * currentHeight;
            Vector3 cameraOffset = Quaternion.Euler(currentPitch, currentYaw, 0) * Vector3.back * (currentHeight * 0.8f);
            transform.position = targetPosition + heightOffset + cameraOffset;
            transform.LookAt(targetPosition + heightOffset);
        }

        public void FocusOnPosition(Vector3 position)
        {
            targetPosition = new Vector3(position.x, 0, position.z);
        }

        public void SetBounds(Vector2 center, Vector2 size)
        {
            minX = center.x - size.x / 2f;
            maxX = center.x + size.x / 2f;
            minZ = center.y - size.y / 2f;
            maxZ = center.y + size.y / 2f;
        }

        public void ResetCamera()
        {
            targetPosition = Vector3.zero;
            currentHeight = 40f;
            currentPitch = 45f;
            currentYaw = 45f;
        }
    }
}
