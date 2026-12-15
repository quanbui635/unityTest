using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SchoolEscape
{
    /// <summary>
    /// Controls the in-game uGUI HUD:
    /// - Contextual clickable Interact UI Icon projected over nearby doors/buttons
    /// - Persistent "Reset" button that reloads the active scene
    /// - Clean objective hint, Death overlay, and Mission Complete overlay
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Char9Controller player;
        [SerializeField] private Camera mainCamera;

        [Header("Interact UI")]
        [SerializeField] private RectTransform interactRoot;
        [SerializeField] private UnityEngine.UI.Button interactButton;
        [SerializeField] private TMP_Text interactLabel;
        [SerializeField] private Vector2 screenPadding = new Vector2(110f, 90f);

        [Header("HUD Buttons & Banners")]
        [SerializeField] private UnityEngine.UI.Button resetButton;
        [SerializeField] private GameObject deathBanner;
        [SerializeField] private TMP_Text deathReasonText;
        [SerializeField] private GameObject victoryBanner;

        private RectTransform canvasRect;

        private void Awake()
        {
            if (player == null)
                player = FindFirstObjectByType<Char9Controller>();
            if (mainCamera == null)
                mainCamera = Camera.main;

            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
                canvasRect = canvas.GetComponent<RectTransform>();

            if (resetButton != null)
            {
                resetButton.onClick.RemoveListener(OnResetClicked);
                resetButton.onClick.AddListener(OnResetClicked);
            }

            if (interactButton != null)
            {
                interactButton.onClick.RemoveListener(OnInteractClicked);
                interactButton.onClick.AddListener(OnInteractClicked);
            }

            if (interactRoot != null)
                interactRoot.gameObject.SetActive(false);
            if (deathBanner != null)
                deathBanner.SetActive(false);
            if (victoryBanner != null)
                victoryBanner.SetActive(false);
        }

        private void OnEnable()
        {
            if (player != null)
            {
                player.OnDied += HandlePlayerDied;
                player.OnGoalReached += HandleGoalReached;
            }
        }

        private void OnDisable()
        {
            if (player != null)
            {
                player.OnDied -= HandlePlayerDied;
                player.OnGoalReached -= HandleGoalReached;
            }
        }

        public void Configure(
            Char9Controller char9,
            Camera cam,
            RectTransform interactGroup,
            UnityEngine.UI.Button interactBtn,
            TMP_Text interactTxt,
            UnityEngine.UI.Button resetBtn,
            GameObject deathObj,
            TMP_Text deathTxt,
            GameObject victoryObj)
        {
            player = char9;
            mainCamera = cam;
            interactRoot = interactGroup;
            interactButton = interactBtn;
            interactLabel = interactTxt;
            resetButton = resetBtn;
            deathBanner = deathObj;
            deathReasonText = deathTxt;
            victoryBanner = victoryObj;
        }

        private void LateUpdate()
        {
            if (player == null || interactRoot == null)
                return;

            if (mainCamera == null)
                mainCamera = Camera.main;

            var target = player.CurrentInteractable;
            bool show = target != null && !player.IsDead && mainCamera != null;

            if (interactRoot.gameObject.activeSelf != show)
                interactRoot.gameObject.SetActive(show);

            if (!show)
                return;

            if (interactLabel != null)
                interactLabel.text = target.PromptLabel;

            // Project interactable world anchor onto screen space
            Vector3 worldPos = target.GetPromptWorldPosition();
            Vector3 screenPos = mainCamera.WorldToScreenPoint(worldPos);

            // If target is behind camera, clamp to bottom center so icon stays clickable when standing right next to it
            if (screenPos.z < 0.05f)
            {
                screenPos.x = Screen.width * 0.5f;
                screenPos.y = Screen.height * 0.42f;
            }

            screenPos.x = Mathf.Clamp(screenPos.x, screenPadding.x, Screen.width - screenPadding.x);
            screenPos.y = Mathf.Clamp(screenPos.y, screenPadding.y, Screen.height - screenPadding.y);

            if (canvasRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, null, out Vector2 localPoint))
            {
                interactRoot.anchoredPosition = localPoint;
            }
            else
            {
                interactRoot.position = screenPos;
            }

            // Gentle inviting pulse
            float pulse = 1f + 0.045f * Mathf.Sin(Time.unscaledTime * 5f);
            interactRoot.localScale = new Vector3(pulse, pulse, 1f);
        }

        private void OnInteractClicked()
        {
            if (player != null)
                player.TriggerInteract();
        }

        public void OnResetClicked()
        {
            Time.timeScale = 1f;
            Scene active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0)
                SceneManager.LoadScene(active.buildIndex);
            else
                SceneManager.LoadScene(active.name);
        }

        private void HandlePlayerDied(string reason)
        {
            if (interactRoot != null)
                interactRoot.gameObject.SetActive(false);

            if (deathReasonText != null)
                deathReasonText.text = reason;

            if (deathBanner != null)
                deathBanner.SetActive(true);
        }

        private void HandleGoalReached()
        {
            if (victoryBanner != null)
                victoryBanner.SetActive(true);
        }
    }
}
