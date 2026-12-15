using UnityEngine;

namespace SchoolEscape
{
    /// <summary>
    /// Base class for all world objects Char9 can interact with (Vent Doors, Platform Button).
    /// </summary>
    public abstract class InteractableBase : MonoBehaviour
    {
        [Header("Interaction Settings")]
        [SerializeField] protected string promptLabel = "Interact";
        [SerializeField] protected float interactRadius = 3.0f;
        [SerializeField] protected float maxVerticalDelta = 2.4f;
        [SerializeField] protected Vector3 promptWorldOffset = new Vector3(0f, 0.8f, 0f);
        [SerializeField] protected Transform customAnchor;

        public virtual string PromptLabel => promptLabel;
        public float InteractRadius => interactRadius;
        public float MaxVerticalDelta => maxVerticalDelta;

        public virtual bool CanInteract => true;

        /// <summary>
        /// World point used for distance checks and projecting the on-screen Interact UI icon.
        /// </summary>
        public virtual Vector3 GetInteractionPoint()
        {
            if (customAnchor != null)
                return customAnchor.position;

            var rend = GetComponentInChildren<Renderer>();
            if (rend != null)
                return rend.bounds.center;

            return transform.position;
        }

        public virtual Vector3 GetPromptWorldPosition()
        {
            return GetInteractionPoint() + promptWorldOffset;
        }

        public virtual bool IsInRange(Vector3 actorPosition)
        {
            if (!CanInteract)
                return false;

            Vector3 target = GetInteractionPoint();
            float dy = Mathf.Abs(actorPosition.y - target.y);
            if (dy > maxVerticalDelta)
                return false;

            Vector2 a = new Vector2(actorPosition.x, actorPosition.z);
            Vector2 b = new Vector2(target.x, target.z);
            return Vector2.Distance(a, b) <= interactRadius;
        }

        public abstract void Interact(Char9Controller actor);

        public void ConfigureBase(string label, float radius, float verticalDelta, Vector3 uiOffset, Transform anchor = null)
        {
            promptLabel = label;
            interactRadius = radius;
            maxVerticalDelta = verticalDelta;
            promptWorldOffset = uiOffset;
            customAnchor = anchor;
        }
    }
}
