using UnityEngine;
using UnityEngine.InputSystem;
using CleanSnow.Core;
using CleanSnow.Snow;

namespace CleanSnow.Player
{
    /// <summary>
    /// First-person player controller driven by the New Input System (Player/Move & Player/Look).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("FPP Camera & Look")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float mouseSensitivity = 0.15f;
        [SerializeField] private float gamepadLookSensitivity = 120f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 6.5f;
        [SerializeField] private float gravity = -18f;

        [Header("Snow Surface (snow hills are solid, like packed sand)")]
        [Tooltip("How deep the feet sink into soft snow before standing on it.")]
        [SerializeField] private float snowSinkDepth = 0.28f;
        [Tooltip("Rise/run above which a carved snow wall blocks walking (1.25 ≈ 51°).")]
        [SerializeField] private float maxSnowClimbSlope = 1.25f;
        [Tooltip("Walls lower than this can always be stepped onto.")]
        [SerializeField] private float maxSnowStepUp = 0.6f;
        [Tooltip("Keeps the player glued to the snow while walking downhill.")]
        [SerializeField] private float snowSnapDownDistance = 0.45f;

        private bool groundedOnSnow;
        private float steepSnowBlockedTimer;

        private CharacterController characterController;
        private InputAction moveAction;
        private InputAction lookAction;
        private float cameraPitch;
        private float verticalVelocity;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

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

        public void SetMoveSpeed(float speed)
        {
            moveSpeed = Mathf.Max(0.5f, speed);
        }

        private void Update()
        {
            if (characterController == null)
                return;

            if (GameManager.Instance != null && GameManager.Instance.IsGameplayInputLocked)
            {
                ApplyGravityOnly();
                return;
            }

            HandleLook();
            HandleMove();
        }

        private void HandleLook()
        {
            if (Cursor.lockState != CursorLockMode.Locked || lookAction == null)
                return;

            Vector2 look = lookAction.ReadValue<Vector2>();
            if (look.sqrMagnitude <= 0.000001f)
                return;

            bool isPointer = lookAction.activeControl?.device is Pointer;
            float scale = isPointer ? mouseSensitivity : gamepadLookSensitivity * Time.deltaTime;

            float yaw = look.x * scale;
            float pitchDelta = look.y * scale;

            transform.Rotate(Vector3.up, yaw);

            if (cameraTransform != null)
            {
                cameraPitch = Mathf.Clamp(cameraPitch - pitchDelta, minPitch, maxPitch);
                cameraTransform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
            }
        }

        private void HandleMove()
        {
            Vector2 move = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
            Vector3 moveDir = transform.right * move.x + transform.forward * move.y;
            if (moveDir.sqrMagnitude > 1f)
                moveDir.Normalize();

            if (IsGrounded() && verticalVelocity < 0f)
                verticalVelocity = -2f;
            else
                verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = moveDir * moveSpeed;
            velocity.y = verticalVelocity;
            MoveWithSnowSupport(velocity * Time.deltaTime);
        }

        private void ApplyGravityOnly()
        {
            if (IsGrounded() && verticalVelocity < 0f)
                verticalVelocity = -2f;
            else
                verticalVelocity += gravity * Time.deltaTime;

            MoveWithSnowSupport(new Vector3(0f, verticalVelocity, 0f) * Time.deltaTime);
        }

        private bool IsGrounded() => characterController.isGrounded || groundedOnSnow;

        /// <summary>
        /// Moves the CharacterController, then resolves it against the deformable snow heightfield
        /// (which has no MeshCollider) so snow hills & mountains are solid and walkable instead of walk-through.
        /// </summary>
        private void MoveWithSnowSupport(Vector3 displacement)
        {
            Vector3 previousPosition = transform.position;
            characterController.Move(displacement);

            SnowGridManager grid = SnowGridManager.Instance;
            if (grid == null || !characterController.enabled)
            {
                groundedOnSnow = false;
                return;
            }

            bool canSnap = groundedOnSnow && verticalVelocity <= 0f;
            groundedOnSnow = grid.ResolveCharacterOnSnow(
                characterController,
                previousPosition,
                canSnap,
                snowSinkDepth,
                maxSnowClimbSlope,
                maxSnowStepUp,
                snowSnapDownDistance,
                ref steepSnowBlockedTimer);

            if (groundedOnSnow && verticalVelocity < -2f)
                verticalVelocity = -2f;
        }
    }
}
