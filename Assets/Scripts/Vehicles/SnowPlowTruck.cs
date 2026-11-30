using UnityEngine;
using UnityEngine.InputSystem;
using CleanSnow.Core;
using CleanSnow.Player;
using CleanSnow.Snow;
using CleanSnow.UI;

namespace CleanSnow.Vehicles
{
    /// <summary>
    /// Drivable Snow Plow Truck with wide plow blade, large snow container, and FPP cabin view.
    /// Reuses SnowClearerAgent (TransformOffset) and MeltingStation automatically.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(SnowContainer), typeof(SnowClearerAgent))]
    public class SnowPlowTruck : MonoBehaviour
    {
        [Header("Scene & Player Links")]
        [SerializeField] private Transform cabinSeatPoint;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private Transform visualsRoot;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private Transform playerCameraTransform;
        [SerializeField] private HUDController hudController;
        [SerializeField] private ClearingRangeIndicator playerRangeIndicator;

        [Header("Driving & Cabin Look")]
        [SerializeField] private float forwardSpeed = 14.5f;
        [SerializeField] private float reverseSpeed = 5.5f;
        [SerializeField] private float turnSpeed = 95f;
        [SerializeField] private float mouseLookSensitivity = 0.12f;
        [SerializeField] private float interactDistance = 3.8f;
        [SerializeField] private Vector2 minArenaBounds = new Vector2(-77.5f, -29.5f);
        [SerializeField] private Vector2 maxArenaBounds = new Vector2(77.5f, 125.5f);
        [SerializeField] private float gravity = -18f;

        private CharacterController truckController;
        private SnowContainer truckContainer;
        private SnowClearerAgent truckClearer;

        private CharacterController playerCC;
        private SnowContainer playerSnowContainer;
        private SnowClearerAgent playerClearer;
        private PlayerToolVisual playerToolVisual;

        private InputAction moveAction;
        private InputAction lookAction;
        private float cabinYaw;
        private float cabinPitch;
        private float verticalVelocity;
        private bool truckGroundedOnSnow;
        private float truckSteepBlockedTimer;
        private Vector3 savedCamLocalPos = new Vector3(0f, 1.6f, 0f);
        private bool wasPromptShown;

        public bool IsUnlocked { get; private set; }
        public bool IsPlayerDriving { get; private set; }

        private void Awake()
        {
            truckController = GetComponent<CharacterController>();
            truckContainer = GetComponent<SnowContainer>();
            truckClearer = GetComponent<SnowClearerAgent>();

            if (playerController != null)
            {
                playerCC = playerController.GetComponent<CharacterController>();
                playerSnowContainer = playerController.GetComponent<SnowContainer>();
                playerClearer = playerController.GetComponent<SnowClearerAgent>();
                playerToolVisual = playerController.GetComponentInChildren<PlayerToolVisual>(true);
            }

            if (InputSystem.actions != null)
            {
                InputSystem.actions.Enable();
                moveAction = InputSystem.actions.FindAction("Player/Move");
                lookAction = InputSystem.actions.FindAction("Player/Look");
            }
        }

        private void OnEnable()
        {
            if (InputSystem.actions != null)
            {
                InputSystem.actions.Enable();
                if (moveAction == null) moveAction = InputSystem.actions.FindAction("Player/Move");
                if (lookAction == null) lookAction = InputSystem.actions.FindAction("Player/Look");
            }
        }

        public void UnlockAndActivate()
        {
            IsUnlocked = true;
            gameObject.SetActive(true);

            if (truckClearer != null)
            {
                truckClearer.SetEmitFeedback(true);
                truckClearer.SetClearingEnabled(IsPlayerDriving);
            }
        }

        private void Update()
        {
            if (!IsUnlocked)
                return;

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            {
                if (wasPromptShown && hudController != null)
                {
                    hudController.SetInteractPrompt(false, string.Empty);
                    wasPromptShown = false;
                }
                return;
            }

            bool uiLocked = GameManager.Instance != null && GameManager.Instance.IsGameplayInputLocked;

            if (IsPlayerDriving)
            {
                if (!uiLocked)
                {
                    if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                    {
                        ExitTruck();
                        return;
                    }

                    HandleDriving();
                    HandleCabinLook();
                }
                else
                {
                    ApplyGravityOnly();
                }
            }
            else
            {
                ApplyGravityOnly();

                bool nearTruck = false;
                if (!uiLocked && playerController != null)
                {
                    Vector3 pPos = playerController.transform.position;
                    Vector3 tPos = transform.position;
                    float dist = Vector2.Distance(new Vector2(pPos.x, pPos.z), new Vector2(tPos.x, tPos.z));
                    nearTruck = dist <= interactDistance;
                }

                if (hudController != null)
                {
                    if (nearTruck)
                    {
                        hudController.SetInteractPrompt(true, "Nhấn [E] để lái Xe tải ủi tuyết");
                        wasPromptShown = true;
                    }
                    else if (wasPromptShown)
                    {
                        hudController.SetInteractPrompt(false, string.Empty);
                        wasPromptShown = false;
                    }
                }

                if (nearTruck && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                    EnterTruck();
            }
        }

        public void EnterTruck()
        {
            if (!IsUnlocked || IsPlayerDriving || playerController == null)
                return;

            IsPlayerDriving = true;

            if (playerCameraTransform != null)
                savedCamLocalPos = playerCameraTransform.localPosition;

            playerController.enabled = false;
            if (playerCC != null) playerCC.enabled = false;
            if (playerClearer != null) playerClearer.enabled = false;
            if (playerToolVisual != null) playerToolVisual.gameObject.SetActive(false);
            if (playerRangeIndicator != null) playerRangeIndicator.SetVisible(false);

            if (playerCameraTransform != null && cabinSeatPoint != null)
            {
                playerCameraTransform.SetParent(cabinSeatPoint, false);
                playerCameraTransform.localPosition = Vector3.zero;
                playerCameraTransform.localRotation = Quaternion.identity;
            }

            cabinYaw = 0f;
            cabinPitch = 8f;
            if (playerCameraTransform != null)
                playerCameraTransform.localRotation = Quaternion.Euler(cabinPitch, cabinYaw, 0f);

            if (truckClearer != null)
                truckClearer.SetClearingEnabled(true);

            if (hudController != null)
            {
                hudController.SetTrackedSnowContainer(truckContainer, "Thùng xe ủi");
                hudController.SetInteractPrompt(true, "Đang lái Xe tải ủi tuyết  •  WASD: Lái  •  [E]: Xuống xe");
                wasPromptShown = true;
            }
        }

        public void ExitTruck()
        {
            if (!IsPlayerDriving || playerController == null)
                return;

            IsPlayerDriving = false;

            if (truckClearer != null)
                truckClearer.SetClearingEnabled(false);

            Vector3 targetPlayerPos = exitPoint != null
                ? exitPoint.position
                : transform.position + transform.right * 2.1f;

            targetPlayerPos.x = Mathf.Clamp(targetPlayerPos.x, minArenaBounds.x, maxArenaBounds.x);
            targetPlayerPos.z = Mathf.Clamp(targetPlayerPos.z, minArenaBounds.y, maxArenaBounds.y);
            targetPlayerPos.y = 0f;

            playerController.transform.position = targetPlayerPos;
            playerController.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

            if (playerCameraTransform != null)
            {
                playerCameraTransform.SetParent(playerController.transform, false);
                playerCameraTransform.localPosition = savedCamLocalPos;
                playerCameraTransform.localRotation = Quaternion.identity;
            }

            if (playerCC != null) playerCC.enabled = true;
            playerController.enabled = true;
            if (playerClearer != null) playerClearer.enabled = true;
            if (playerToolVisual != null) playerToolVisual.gameObject.SetActive(true);

            if (hudController != null)
            {
                hudController.SetTrackedSnowContainer(playerSnowContainer, "Túi tuyết");
                hudController.SetInteractPrompt(false, string.Empty);
                wasPromptShown = false;
            }
        }

        private void HandleDriving()
        {
            Vector2 move = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
            float throttle = move.y;
            float steer = move.x;

            if (Mathf.Abs(steer) > 0.05f)
            {
                float steerDir = throttle < -0.1f ? -1f : 1f;
                transform.Rotate(Vector3.up, steer * steerDir * turnSpeed * Time.deltaTime);
            }

            float speed = throttle >= 0f ? forwardSpeed : reverseSpeed;
            Vector3 horizMove = transform.forward * (throttle * speed);

            if ((truckController.isGrounded || truckGroundedOnSnow) && verticalVelocity < 0f)
                verticalVelocity = -2f;
            else
                verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = horizMove + Vector3.up * verticalVelocity;
            MoveTruckWithSnowSupport(velocity * Time.deltaTime);
        }

        private void MoveTruckWithSnowSupport(Vector3 displacement)
        {
            Vector3 previousPosition = transform.position;
            truckController.Move(displacement);

            SnowGridManager grid = SnowGridManager.Instance;
            if (grid == null || !truckController.enabled)
            {
                truckGroundedOnSnow = false;
                return;
            }

            bool canSnap = truckGroundedOnSnow && verticalVelocity <= 0f;
            truckGroundedOnSnow = grid.ResolveCharacterOnSnow(
                truckController, previousPosition, canSnap,
                0.35f, 1.1f, 0.55f, 0.5f, ref truckSteepBlockedTimer);

            if (truckGroundedOnSnow && verticalVelocity < -2f)
                verticalVelocity = -2f;

            Vector3 p = transform.position;
            float clampedX = Mathf.Clamp(p.x, minArenaBounds.x, maxArenaBounds.x);
            float clampedZ = Mathf.Clamp(p.z, minArenaBounds.y, maxArenaBounds.y);
            if (!Mathf.Approximately(clampedX, p.x) || !Mathf.Approximately(clampedZ, p.z))
            {
                truckController.enabled = false;
                transform.position = new Vector3(clampedX, p.y, clampedZ);
                truckController.enabled = true;
            }
        }

        private void HandleCabinLook()
        {
            if (Cursor.lockState != CursorLockMode.Locked || lookAction == null || playerCameraTransform == null)
                return;

            Vector2 look = lookAction.ReadValue<Vector2>();
            if (look.sqrMagnitude <= 0.000001f)
                return;

            bool isGamepad = lookAction.activeControl?.device is Gamepad;
            float scale = isGamepad ? 90f * Time.deltaTime : mouseLookSensitivity;

            cabinYaw = Mathf.Clamp(cabinYaw + look.x * scale, -55f, 55f);
            cabinPitch = Mathf.Clamp(cabinPitch - look.y * scale, -25f, 35f);
            playerCameraTransform.localRotation = Quaternion.Euler(cabinPitch, cabinYaw, 0f);
        }

        private void ApplyGravityOnly()
        {
            if (truckController == null || !truckController.enabled)
                return;

            if ((truckController.isGrounded || truckGroundedOnSnow) && verticalVelocity < 0f)
                verticalVelocity = -2f;
            else
                verticalVelocity += gravity * Time.deltaTime;

            MoveTruckWithSnowSupport(new Vector3(0f, verticalVelocity, 0f) * Time.deltaTime);
        }
    }
}
