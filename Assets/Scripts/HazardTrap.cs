using UnityEngine;

namespace SchoolEscape
{
    /// <summary>
    /// Kills Char9 on contact (traps or pit/abyss kill zone in Room 2).
    /// Supports optional pulsing emissive glow and optional patrol oscillation.
    /// </summary>
    public class HazardTrap : MonoBehaviour
    {
        [Header("Hazard Info")]
        [SerializeField] private string deathReason = "Touched a trap!";
        [SerializeField] private bool pulseEmission = true;
        [SerializeField] private Color emissionColor = new Color(1f, 0.12f, 0.08f);
        [SerializeField] private float pulseSpeed = 3.5f;

        [Header("Optional Patrol Motion")]
        [SerializeField] private bool oscillate = false;
        [SerializeField] private Vector3 oscillateOffset = Vector3.zero;
        [SerializeField] private float oscillateSpeed = 1.6f;

        private Vector3 startPos;
        private Renderer cachedRenderer;
        private MaterialPropertyBlock propBlock;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public string DeathReason => deathReason;

        private void Awake()
        {
            startPos = transform.position;
            cachedRenderer = GetComponent<Renderer>();
            if (cachedRenderer != null && pulseEmission)
                propBlock = new MaterialPropertyBlock();
        }

        public void Configure(string reason, bool pulse, bool move = false, Vector3 moveOffset = default, float moveSpeed = 1.5f)
        {
            deathReason = reason;
            pulseEmission = pulse;
            oscillate = move;
            oscillateOffset = moveOffset;
            oscillateSpeed = moveSpeed;
        }

        private void Update()
        {
            if (oscillate)
            {
                float wave = Mathf.Sin(Time.time * oscillateSpeed);
                transform.position = startPos + oscillateOffset * wave;
            }

            if (pulseEmission && cachedRenderer != null && propBlock != null)
            {
                float intensity = 0.8f + 0.7f * (0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed));
                cachedRenderer.GetPropertyBlock(propBlock);
                propBlock.SetColor(EmissionColorId, emissionColor * intensity);
                cachedRenderer.SetPropertyBlock(propBlock);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            TryKill(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryKill(other);
        }

        private void TryKill(Collider other)
        {
            if (other == null)
                return;

            var player = other.GetComponentInParent<Char9Controller>();
            if (player != null && !player.IsDead)
            {
                player.Die(deathReason);
            }
        }
    }
}
