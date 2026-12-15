using UnityEngine;

namespace SchoolEscape
{
    /// <summary>
    /// Closed vent grate door that opens smoothly when Char9 interacts with it.
    /// Pivots around a hinge point so the mesh swings cleanly out of the vent passage.
    /// </summary>
    public class VentDoor : InteractableBase
    {
        [Header("Door Motion")]
        [SerializeField] private Transform doorPivot;
        [SerializeField] private Vector3 openLocalEuler = new Vector3(-95f, 0f, 0f);
        [SerializeField] private Vector3 openLocalOffset = Vector3.zero;
        [SerializeField] private float openDuration = 0.65f;
        [SerializeField] private Collider blockingCollider;
        [SerializeField] private bool triggerVictoryOnOpen = false;

        private bool isOpen;
        private bool isAnimating;
        private float animTimer;
        private Quaternion closedRot;
        private Quaternion targetRot;
        private Vector3 closedPos;
        private Vector3 targetPos;

        public bool IsOpen => isOpen;
        public override bool CanInteract => !isOpen;

        private void Awake()
        {
            if (doorPivot == null)
                doorPivot = transform;

            closedRot = doorPivot.localRotation;
            targetRot = closedRot * Quaternion.Euler(openLocalEuler);
            closedPos = doorPivot.localPosition;
            targetPos = closedPos + openLocalOffset;
        }

        public void ConfigureDoor(
            Transform pivot,
            Vector3 eulerDelta,
            Vector3 posOffset,
            float duration,
            Collider blocker,
            bool victoryOnOpen = false)
        {
            doorPivot = pivot;
            openLocalEuler = eulerDelta;
            openLocalOffset = posOffset;
            openDuration = duration;
            blockingCollider = blocker;
            triggerVictoryOnOpen = victoryOnOpen;
        }

        public override void Interact(Char9Controller actor)
        {
            if (isOpen)
                return;

            isOpen = true;
            isAnimating = true;
            animTimer = 0f;

            if (blockingCollider != null)
                blockingCollider.enabled = false;

            // Also disable any non-trigger colliders directly on the door mesh so the vent is unobstructed
            var cols = GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (!cols[i].isTrigger)
                    cols[i].enabled = false;
            }

            if (triggerVictoryOnOpen && actor != null)
            {
                actor.ReachGoal();
            }
        }

        private void Update()
        {
            if (!isAnimating || doorPivot == null)
                return;

            animTimer += Time.deltaTime;
            float t = Mathf.Clamp01(animTimer / Mathf.Max(0.05f, openDuration));
            // Smooth ease-out cubic
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            doorPivot.localRotation = Quaternion.Slerp(closedRot, targetRot, eased);
            doorPivot.localPosition = Vector3.Lerp(closedPos, targetPos, eased);

            if (t >= 1f)
                isAnimating = false;
        }
    }
}
