using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using CleanSnow.Audio;
using CleanSnow.Player;
using CleanSnow.UI;
using CleanSnow.Vehicles;

namespace CleanSnow.Core
{
    /// <summary>
    /// Controls the heavy vertical-sliding Arctic warehouse blast door, inside/outside button lights,
    /// [E] interaction prompt within 3.5m, BoxCollider slide, and NavMeshObstacle carving.
    /// </summary>
    public class HeavyIronDoorController : MonoBehaviour
    {
        [Header("Door Assembly")]
        [SerializeField] private Transform doorTransform;
        [SerializeField] private BoxCollider doorCollider;
        [SerializeField] private NavMeshObstacle doorObstacle;
        [SerializeField] private Transform interactionAnchor;

        [Header("Button Panels (Inside & Outside)")]
        [SerializeField] private Renderer insideButtonRenderer;
        [SerializeField] private Renderer outsideButtonRenderer;
        [SerializeField] private Light insideButtonLight;
        [SerializeField] private Light outsideButtonLight;

        [Header("Behavior")]
        [SerializeField] private bool startOpen = false;
        [SerializeField] private float interactRadius = 3.5f;
        [SerializeField] private float openHeightOffset = 3.12f;
        [SerializeField] private float slideSpeed = 2.4f;

        [Header("Button Indicator Colors")]
        [SerializeField] private Color closedColor = new Color(1.0f, 0.45f, 0.12f, 1f);
        [SerializeField] private Color openColor = new Color(0.12f, 0.92f, 0.55f, 1f);

        private PlayerController playerController;
        private SnowPlowTruck plowTruck;
        private HUDController hudController;
        private FabricatorTerminal fabricatorTerminal;
        private MaterialPropertyBlock buttonPropBlock;

        private Vector3 closedLocalPos;
        private bool targetOpen;
        private float openProgress;
        private bool wasPromptShown;
        private float lastToggleTime = -1f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public bool IsOpen => targetOpen;
        public float OpenProgress => openProgress;

        private void Awake()
        {
            if (doorTransform != null)
                closedLocalPos = doorTransform.localPosition;

            if (doorCollider == null && doorTransform != null)
                doorCollider = doorTransform.GetComponentInChildren<BoxCollider>();

            if (doorObstacle == null && doorTransform != null)
                doorObstacle = doorTransform.GetComponentInChildren<NavMeshObstacle>();

            if (interactionAnchor == null)
                interactionAnchor = doorTransform != null ? doorTransform : transform;

            buttonPropBlock = new MaterialPropertyBlock();
        }

        private void Start()
        {
            playerController = FindFirstObjectByType<PlayerController>();
            plowTruck = FindFirstObjectByType<SnowPlowTruck>(FindObjectsInactive.Include);
            hudController = FindFirstObjectByType<HUDController>();

            SetDoorOpen(startOpen, instant: true);
        }

        public void ToggleDoor()
        {
            if (Time.unscaledTime - lastToggleTime < 0.15f)
                return;

            lastToggleTime = Time.unscaledTime;
            SetDoorOpen(!targetOpen, instant: false);
            FeedbackManager.Instance?.PlayCameraShake(0.016f, 0.32f);
            AudioManager.Instance?.PlayUpgradeBuy();
        }

        public void SetDoorOpen(bool open, bool instant = false)
        {
            targetOpen = open;
            if (instant)
                openProgress = open ? 1f : 0f;

            ApplyDoorPoseAndState();
            UpdateButtonIndicators();
        }

        private void Update()
        {
            if (!targetOpen && openProgress < 0.72f && IsPlayerInsideDoorway())
            {
                SetDoorOpen(true, instant: false);
            }

            float goal = targetOpen ? 1f : 0f;
            if (!Mathf.Approximately(openProgress, goal))
            {
                float step = (slideSpeed / Mathf.Max(0.1f, openHeightOffset)) * Time.deltaTime;
                openProgress = Mathf.MoveTowards(openProgress, goal, step);
                ApplyDoorPoseAndState();
            }

            UpdateInteraction();
        }

        private bool IsPlayerInsideDoorway()
        {
            if (playerController == null)
                return false;

            Vector3 anchorPos = interactionAnchor != null ? interactionAnchor.position : transform.position;
            Vector3 pPos = playerController.transform.position;
            return Mathf.Abs(pPos.x - anchorPos.x) < 2.2f && Mathf.Abs(pPos.z - anchorPos.z) < 0.75f;
        }

        private void ApplyDoorPoseAndState()
        {
            float eased = Mathf.SmoothStep(0f, 1f, openProgress);
            if (doorTransform != null)
                doorTransform.localPosition = closedLocalPos + Vector3.up * (eased * openHeightOffset);

            if (doorObstacle != null)
                doorObstacle.enabled = openProgress < 0.65f;

            if (Application.isPlaying)
                Physics.SyncTransforms();
        }

        private void UpdateInteraction()
        {
            bool uiLocked = GameManager.Instance != null && GameManager.Instance.IsGameplayInputLocked;
            bool drivingTruck = plowTruck != null && plowTruck.IsPlayerDriving;
            if (fabricatorTerminal == null)
                fabricatorTerminal = FindFirstObjectByType<FabricatorTerminal>();
            bool lookingAtFabricator = fabricatorTerminal != null && fabricatorTerminal.IsPromptActive;

            if (uiLocked || drivingTruck || lookingAtFabricator || playerController == null)
            {
                ClearPromptIfOwned();
                return;
            }

            Vector3 pPos = playerController.transform.position;
            Vector3 anchorPos = interactionAnchor != null ? interactionAnchor.position : transform.position;
            float dx = pPos.x - anchorPos.x;
            float dz = pPos.z - anchorPos.z;
            bool inRange = (dx * dx + dz * dz) <= interactRadius * interactRadius;

            if (inRange)
            {
                if (hudController != null)
                {
                    hudController.SetInteractPrompt(true, targetOpen ? "[E] Đóng cửa sắt" : "[E] Mở cửa sắt");
                    wasPromptShown = true;
                }

                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                {
                    ToggleDoor();
                    if (hudController != null)
                        hudController.SetInteractPrompt(true, targetOpen ? "[E] Đóng cửa sắt" : "[E] Mở cửa sắt");
                }
            }
            else
            {
                ClearPromptIfOwned();
            }
        }

        private void ClearPromptIfOwned()
        {
            if (!wasPromptShown)
                return;

            wasPromptShown = false;
            if (hudController != null)
                hudController.SetInteractPrompt(false, string.Empty);
        }

        private void UpdateButtonIndicators()
        {
            Color activeCol = targetOpen ? openColor : closedColor;
            ApplyButtonMaterial(insideButtonRenderer, activeCol);
            ApplyButtonMaterial(outsideButtonRenderer, activeCol);

            if (insideButtonLight != null)
                insideButtonLight.color = activeCol;
            if (outsideButtonLight != null)
                outsideButtonLight.color = activeCol;
        }

        private void ApplyButtonMaterial(Renderer rend, Color col)
        {
            if (rend == null)
                return;

            if (buttonPropBlock == null)
                buttonPropBlock = new MaterialPropertyBlock();

            rend.GetPropertyBlock(buttonPropBlock);
            buttonPropBlock.SetColor(BaseColorId, col);
            buttonPropBlock.SetColor(ColorId, col);
            buttonPropBlock.SetColor(EmissionColorId, col * 2.4f);
            rend.SetPropertyBlock(buttonPropBlock);
        }
    }
}
