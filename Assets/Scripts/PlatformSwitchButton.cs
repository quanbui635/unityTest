using UnityEngine;

namespace SchoolEscape
{
    /// <summary>
    /// Interactive wall button in Room 2 that extends the retracted wall platforms when pressed.
    /// </summary>
    public class PlatformSwitchButton : InteractableBase
    {
        [Header("Button References")]
        [SerializeField] private Transform buttonCap;
        [SerializeField] private Vector3 pressedLocalOffset = new Vector3(0f, 0f, -0.10f);
        [SerializeField] private Renderer buttonRenderer;
        [SerializeField] private Material idleMaterial;
        [SerializeField] private Material pressedMaterial;
        [SerializeField] private RetractablePlatform[] platforms;

        private bool isPressed;
        private Vector3 initialCapPos;
        private float pressAnim;

        public bool IsPressed => isPressed;
        public override bool CanInteract => !isPressed;

        private void Awake()
        {
            if (buttonCap == null)
                buttonCap = transform;

            initialCapPos = buttonCap.localPosition;

            if (buttonRenderer != null && idleMaterial != null)
                buttonRenderer.sharedMaterial = idleMaterial;
        }

        public void ConfigureButton(
            Transform cap,
            Vector3 offset,
            Renderer rend,
            Material idleMat,
            Material pressedMat,
            RetractablePlatform[] targetPlatforms)
        {
            buttonCap = cap;
            pressedLocalOffset = offset;
            buttonRenderer = rend;
            idleMaterial = idleMat;
            pressedMaterial = pressedMat;
            platforms = targetPlatforms;
        }

        public override void Interact(Char9Controller actor)
        {
            if (isPressed)
                return;

            isPressed = true;
            pressAnim = 0f;

            if (buttonRenderer != null && pressedMaterial != null)
                buttonRenderer.sharedMaterial = pressedMaterial;

            if (platforms != null)
            {
                for (int i = 0; i < platforms.Length; i++)
                {
                    if (platforms[i] != null)
                        platforms[i].Extend();
                }
            }
        }

        private void Update()
        {
            if (isPressed && pressAnim < 1f && buttonCap != null)
            {
                pressAnim = Mathf.Clamp01(pressAnim + Time.deltaTime * 5f);
                buttonCap.localPosition = Vector3.Lerp(initialCapPos, initialCapPos + pressedLocalOffset, pressAnim);
            }
        }
    }
}
