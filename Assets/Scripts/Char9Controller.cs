using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SchoolEscape
{
    /// <summary>
    /// Third-person character controller for Char9 using the Unity Input System.
    /// Supports WASD movement, Space jumping, Animator state driving (Idle, Run, Jump, Interact, Death),
    /// proximity detection for interactables, and hazard/pit death handling.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Char9Controller : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform cameraTransform;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 7.2f;
        [SerializeField] private float airControl = 0.85f;
        [SerializeField] private float turnSpeed = 14f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpHeight = 2.4f;
        [SerializeField] private float gravity = -28f;
        [SerializeField] private float coyoteTime = 0.14f;
        [SerializeField] private float jumpBufferTime = 0.14f;
        [SerializeField] private LayerMask groundLayers = ~0;

        [Header("Interaction")]
        [SerializeField] private float interactLockDuration = 0.45f;

        [Header("Room 2 Abyss Safety")]
        [SerializeField] private float room2MinX = 17.35f;
        [SerializeField] private float room2PitKillY = 1.45f;
        [SerializeField] private float room2DeadFloorY = 0.88f;

        private CharacterController controller;
        private InteractableBase[] allInteractables;

        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private float coyoteTimer;
        private float jumpBufferTimer;
        private float interactLockTimer;
        private bool wasGrounded;
        private bool isDead;
        private bool hasReachedGoal;
        private string deathReason = string.Empty;

        // Cached Animator hashes
        private static readonly int HashIsRunning = Animator.StringToHash("IsRunning");
        private static readonly int HashIsGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int HashJump = Animator.StringToHash("Jump");
        private static readonly int HashInteract = Animator.StringToHash("Interact");
        private static readonly int HashIsDead = Animator.StringToHash("IsDead");

        public InteractableBase CurrentInteractable { get; private set; }
        public bool IsDead => isDead;
        public bool HasReachedGoal => hasReachedGoal;
        public string DeathReason => deathReason;
        public bool IsGrounded => wasGrounded;

        public event Action<string> OnDied;
        public event Action OnGoalReached;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

            allInteractables = FindObjectsByType<InteractableBase>(FindObjectsSortMode.None);
        }

        public void ConfigureReferences(Animator anim, Transform camTransform)
        {
            animator = anim;
            cameraTransform = camTransform;
        }

        private void Update()
        {
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

            if (isDead)
            {
                UpdateDeadFall();
                CurrentInteractable = null;
                return;
            }

            if (interactLockTimer > 0f)
                interactLockTimer -= Time.deltaTime;

            bool grounded = CheckGrounded();
            if (grounded)
            {
                coyoteTimer = coyoteTime;
                if (verticalVelocity < 0f)
                    verticalVelocity = -2.5f;
            }
            else
            {
                coyoteTimer -= Time.deltaTime;
            }

            Vector2 moveInput = Vector2.zero;
            bool jumpPressed = false;

            var kb = Keyboard.current;
            if (kb != null && interactLockTimer <= 0f)
            {
                if (kb.wKey.isPressed) moveInput.y += 1f;
                if (kb.sKey.isPressed) moveInput.y -= 1f;
                if (kb.dKey.isPressed) moveInput.x += 1f;
                if (kb.aKey.isPressed) moveInput.x -= 1f;
                if (moveInput.sqrMagnitude > 1f)
                    moveInput.Normalize();

                if (kb.spaceKey.wasPressedThisFrame)
                    jumpPressed = true;
            }

            if (jumpPressed)
                jumpBufferTimer = jumpBufferTime;
            else
                jumpBufferTimer -= Time.deltaTime;

            // Camera-relative horizontal movement
            Vector3 desiredMove = Vector3.zero;
            if (moveInput.sqrMagnitude > 0.001f)
            {
                Vector3 camForward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
                Vector3 camRight = cameraTransform != null ? cameraTransform.right : Vector3.right;
                camForward.y = 0f;
                camRight.y = 0f;
                camForward.Normalize();
                camRight.Normalize();

                desiredMove = (camForward * moveInput.y + camRight * moveInput.x).normalized;

                Quaternion targetRot = Quaternion.LookRotation(desiredMove, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }

            Vector3 targetHoriz = desiredMove * moveSpeed;
            float accel = grounded ? 18f : 18f * airControl;
            horizontalVelocity = Vector3.Lerp(horizontalVelocity, targetHoriz, 1f - Mathf.Exp(-accel * Time.deltaTime));

            // Execute Jump
            bool didJump = false;
            if (jumpBufferTimer > 0f && coyoteTimer > 0f)
            {
                verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                grounded = false;
                didJump = true;

                if (animator != null)
                    animator.SetTrigger(HashJump);
            }

            // Apply Gravity
            verticalVelocity += gravity * Time.deltaTime;
            verticalVelocity = Mathf.Max(verticalVelocity, -35f);

            // Move CharacterController
            Vector3 motion = (horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime;
            CollisionFlags flags = controller.Move(motion);

            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
                verticalVelocity = 0f;

            if (!didJump && (flags & CollisionFlags.Below) != 0)
            {
                grounded = true;
                if (verticalVelocity < 0f)
                    verticalVelocity = -2.5f;
            }

            wasGrounded = grounded;

            // Update Animator
            if (animator != null)
            {
                bool running = moveInput.sqrMagnitude > 0.01f && interactLockTimer <= 0f;
                animator.SetBool(HashIsRunning, running);
                animator.SetBool(HashIsGrounded, grounded);
                animator.SetBool(HashIsDead, false);
            }

            // Scan hazards & Room 2 pit kill height
            CheckHazardsAndPit();

            // Update nearest interactable
            if (!isDead)
                UpdateNearestInteractable();
        }

        private bool CheckGrounded()
        {
            if (controller.isGrounded)
                return true;

            // Small sphere check below feet to smooth stair/edge transitions
            float checkRadius = Mathf.Max(0.15f, controller.radius * 0.85f);
            Vector3 sphereOrigin = transform.position + Vector3.up * (checkRadius + 0.04f);
            int mask = groundLayers & ~(1 << gameObject.layer);
            return Physics.SphereCast(sphereOrigin, checkRadius, Vector3.down, out _, 0.14f, mask, QueryTriggerInteraction.Ignore);
        }

        private void CheckHazardsAndPit()
        {
            // Pit/Abyss check in Room 2
            if (transform.position.x >= room2MinX && transform.position.y <= room2PitKillY)
            {
                Die("Fell into the pit in Room 2!");
                return;
            }

            // World void failsafe
            if (transform.position.y < -5f)
            {
                Die("Fell out of bounds!");
                return;
            }

            // Capsule overlap against HazardTrap triggers (guarantees detection even when stationary)
            Vector3 p1 = transform.position + Vector3.up * controller.radius;
            Vector3 p2 = transform.position + Vector3.up * Mathf.Max(controller.radius, controller.height - controller.radius);
            Collider[] hits = Physics.OverlapCapsule(p1, p2, controller.radius * 0.95f, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < hits.Length; i++)
            {
                var hazard = hits[i].GetComponentInParent<HazardTrap>();
                if (hazard != null)
                {
                    Die(hazard.DeathReason);
                    return;
                }

                var goal = hits[i].GetComponentInParent<GoalZone>();
                if (goal != null && !hasReachedGoal)
                {
                    ReachGoal();
                }
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (isDead || hit.collider == null)
                return;

            var hazard = hit.collider.GetComponentInParent<HazardTrap>();
            if (hazard != null)
            {
                Die(hazard.DeathReason);
            }
        }

        private void UpdateDeadFall()
        {
            if (controller == null || !controller.enabled)
                return;

            if (!controller.isGrounded && transform.position.y > room2DeadFloorY)
            {
                verticalVelocity += gravity * Time.deltaTime;
                verticalVelocity = Mathf.Max(verticalVelocity, -20f);
                controller.Move(Vector3.up * (verticalVelocity * Time.deltaTime));
                if (transform.position.y < room2DeadFloorY)
                {
                    Vector3 p = transform.position;
                    p.y = room2DeadFloorY;
                    controller.enabled = false;
                    transform.position = p;
                    controller.enabled = true;
                    verticalVelocity = 0f;
                }
            }
        }

        private void UpdateNearestInteractable()
        {
            if (allInteractables == null || allInteractables.Length == 0)
            {
                CurrentInteractable = null;
                return;
            }

            Vector3 actorCenter = transform.position + Vector3.up * (controller.height * 0.5f);
            InteractableBase best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < allInteractables.Length; i++)
            {
                var item = allInteractables[i];
                if (item == null || !item.gameObject.activeInHierarchy || !item.CanInteract)
                    continue;

                if (!item.IsInRange(actorCenter))
                    continue;

                float distSq = (item.GetInteractionPoint() - actorCenter).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = item;
                }
            }

            CurrentInteractable = best;
        }

        /// <summary>
        /// Invoked when the player left-clicks the Interact UI icon.
        /// Plays the Interact animation and activates the target interactable.
        /// </summary>
        public bool TriggerInteract()
        {
            if (isDead || CurrentInteractable == null || !CurrentInteractable.CanInteract)
                return false;

            var target = CurrentInteractable;

            // Face the interactable cleanly on XZ plane
            Vector3 lookDir = target.GetInteractionPoint() - transform.position;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);

            horizontalVelocity = Vector3.zero;
            interactLockTimer = interactLockDuration;

            if (animator != null)
            {
                animator.SetBool(HashIsRunning, false);
                animator.SetTrigger(HashInteract);
            }

            target.Interact(this);
            UpdateNearestInteractable();
            return true;
        }

        public void Die(string reason)
        {
            if (isDead)
                return;

            isDead = true;
            deathReason = string.IsNullOrEmpty(reason) ? "You died!" : reason;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = Mathf.Min(verticalVelocity, 0f);
            CurrentInteractable = null;

            if (animator != null)
            {
                animator.SetBool(HashIsRunning, false);
                animator.SetBool(HashIsDead, true);
            }

            OnDied?.Invoke(deathReason);
        }

        public void ReachGoal()
        {
            if (hasReachedGoal || isDead)
                return;

            hasReachedGoal = true;
            OnGoalReached?.Invoke();
        }
    }
}
