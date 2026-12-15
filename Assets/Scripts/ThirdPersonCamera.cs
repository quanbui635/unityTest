using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SchoolEscape
{
    /// <summary>
    /// Free third-person follow camera that orbits around Char9 when holding and dragging Left Mouse Button.
    /// Automatically ignores clicks started over uGUI elements (Interact Icon, Reset Button) and pulls in
    /// smoothly to avoid clipping through room and vent walls.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.35f, 0f);

        [Header("Orbit Settings")]
        [SerializeField] private float yaw = 180f;
        [SerializeField] private float pitch = 18f;
        [SerializeField] private float minPitch = -20f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private float mouseSensitivity = 0.28f;

        [Header("Distance & Collision")]
        [SerializeField] private float distance = 4.6f;
        [SerializeField] private float minDistance = 1.6f;
        [SerializeField] private float maxDistance = 7.5f;
        [SerializeField] private float zoomSpeed = 0.35f;
        [SerializeField] private float collisionRadius = 0.25f;
        [SerializeField] private float collisionBuffer = 0.15f;
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private float followSmooth = 16f;

        private bool isDragging;
        private Vector3 smoothedPivot;
        private float currentDistance;

        public float Yaw => yaw;
        public float Pitch => pitch;

        private void Start()
        {
            currentDistance = distance;
            if (target != null)
            {
                smoothedPivot = target.position + pivotOffset;
                ApplyCameraTransform(1f);
            }
        }

        public void Configure(Transform followTarget, float initialYaw, float initialPitch, float initialDist, LayerMask wallMask)
        {
            target = followTarget;
            yaw = initialYaw;
            pitch = initialPitch;
            distance = initialDist;
            currentDistance = initialDist;
            collisionMask = wallMask;
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            HandleMouseInput();

            Vector3 desiredPivot = target.position + pivotOffset;
            float t = 1f - Mathf.Exp(-followSmooth * Time.deltaTime);
            smoothedPivot = Vector3.Lerp(smoothedPivot, desiredPivot, t);

            ApplyCameraTransform(t);
        }

        private void HandleMouseInput()
        {
            var mouse = Mouse.current;
            if (mouse == null)
                return;

            if (mouse.leftButton.wasPressedThisFrame)
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                isDragging = !overUi;
            }

            if (mouse.leftButton.wasReleasedThisFrame || !mouse.leftButton.isPressed)
            {
                isDragging = false;
            }

            if (isDragging)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * mouseSensitivity;
                pitch -= delta.y * mouseSensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * zoomSpeed, minDistance, maxDistance);
            }
        }

        private void ApplyCameraTransform(float smoothFactor)
        {
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredDir = rot * Vector3.back;

            float targetDist = distance;
            if (Physics.SphereCast(smoothedPivot, collisionRadius, desiredDir, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
            {
                targetDist = Mathf.Clamp(hit.distance - collisionBuffer, 0.55f, distance);
            }

            currentDistance = Mathf.Lerp(currentDistance, targetDist, smoothFactor);
            transform.position = smoothedPivot + desiredDir * currentDistance;
            transform.rotation = rot;
        }
    }
}
