using UnityEngine;

namespace SchoolEscape
{
    /// <summary>
    /// Wall platform in Room 2 that starts retracted inside the wall and smoothly extends out
    /// when activated by the room's wall button.
    /// </summary>
    public class RetractablePlatform : MonoBehaviour
    {
        [SerializeField] private Vector3 retractedLocalPosition;
        [SerializeField] private Vector3 extendedLocalPosition;
        [SerializeField] private float extendDuration = 0.55f;
        [SerializeField] private float startDelay = 0f;
        [SerializeField] private Collider walkableCollider;

        private bool isExtended;
        private bool isAnimating;
        private float timer;

        public bool IsExtended => isExtended;

        private void Awake()
        {
            if (walkableCollider == null)
                walkableCollider = GetComponent<Collider>();

            transform.localPosition = retractedLocalPosition;
            if (walkableCollider != null)
                walkableCollider.enabled = false;
        }

        public void Configure(Vector3 retractedPos, Vector3 extendedPos, float duration, float delay, Collider col)
        {
            retractedLocalPosition = retractedPos;
            extendedLocalPosition = extendedPos;
            extendDuration = duration;
            startDelay = delay;
            walkableCollider = col;
            transform.localPosition = retractedPos;
        }

        public void Extend()
        {
            if (isExtended)
                return;

            isExtended = true;
            isAnimating = true;
            timer = -startDelay;

            if (walkableCollider != null)
                walkableCollider.enabled = true;
        }

        private void Update()
        {
            if (!isAnimating)
                return;

            timer += Time.deltaTime;
            if (timer < 0f)
                return;

            float t = Mathf.Clamp01(timer / Mathf.Max(0.05f, extendDuration));
            // Overshoot-free smooth ease-out back/cubic feel
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            transform.localPosition = Vector3.Lerp(retractedLocalPosition, extendedLocalPosition, eased);

            if (t >= 1f)
                isAnimating = false;
        }
    }
}
