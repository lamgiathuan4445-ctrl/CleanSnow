using UnityEngine;
using UnityEngine.InputSystem;
using CleanSnow.Player;
using CleanSnow.UI;

namespace CleanSnow.Core
{
    /// <summary>
    /// ArcticWorkbench interactive station inside the warehouse.
    /// Prompts "[E] Mở Trạm Chế Tạo" when the player looks at it within 2.8m, smoothly glides
    /// the camera to frame the workbench on the left half while opening the Tactile Shop on the right.
    /// </summary>
    public class ArcticWorkbench : MonoBehaviour
    {
        [Header("Interaction & Camera Focus")]
        [SerializeField] private Transform cameraFocusPoint;
        [SerializeField] private float interactDistance = 2.8f;
        [SerializeField] private float closeRangeOverride = 1.6f;
        [SerializeField] private float minLookDot = 0.25f;
        [SerializeField] private float cameraGlideTime = 0.35f;

        private PlayerController player;
        private Camera mainCam;
        private HUDController hud;
        private bool isFocusedOnWorkbench;
        private bool isReturningCamera;
        private bool promptShown;

        private Vector3 savedCamLocalPos;
        private Quaternion savedCamLocalRot;
        private Vector3 camPosVel;

        private void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            mainCam = Camera.main;
            hud = FindFirstObjectByType<HUDController>();
        }

        private void Update()
        {
            if (mainCam == null) mainCam = Camera.main;
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (hud == null) hud = FindFirstObjectByType<HUDController>();
            if (player == null || mainCam == null)
                return;

            GameManager gm = GameManager.Instance;
            bool shopOpen = gm != null && gm.IsUpgradePanelOpen;

            if (shopOpen && isFocusedOnWorkbench)
            {
                HidePrompt();
                if (cameraFocusPoint != null)
                {
                    mainCam.transform.position = Vector3.SmoothDamp(
                        mainCam.transform.position, cameraFocusPoint.position, ref camPosVel, cameraGlideTime * 0.45f, Mathf.Infinity, Time.unscaledDeltaTime);
                    mainCam.transform.rotation = Quaternion.Slerp(
                        mainCam.transform.rotation, cameraFocusPoint.rotation, Time.unscaledDeltaTime * 11f);
                }

                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                    gm.CloseUpgradePanel();
                return;
            }

            if (!shopOpen && isFocusedOnWorkbench)
            {
                isFocusedOnWorkbench = false;
                isReturningCamera = true;
                camPosVel = Vector3.zero;
            }

            if (isReturningCamera)
            {
                mainCam.transform.localPosition = Vector3.SmoothDamp(
                    mainCam.transform.localPosition, savedCamLocalPos, ref camPosVel, cameraGlideTime * 0.35f, Mathf.Infinity, Time.unscaledDeltaTime);
                mainCam.transform.localRotation = Quaternion.Slerp(
                    mainCam.transform.localRotation, savedCamLocalRot, Time.unscaledDeltaTime * 16f);

                if (Vector3.Distance(mainCam.transform.localPosition, savedCamLocalPos) < 0.01f &&
                    Quaternion.Angle(mainCam.transform.localRotation, savedCamLocalRot) < 0.8f)
                {
                    mainCam.transform.localPosition = savedCamLocalPos;
                    mainCam.transform.localRotation = savedCamLocalRot;
                    isReturningCamera = false;
                }
            }

            if (gm != null && gm.IsGameplayInputLocked)
            {
                HidePrompt();
                return;
            }

            Vector3 toBench = (transform.position + Vector3.up * 0.9f) - mainCam.transform.position;
            float flatDist = Vector2.Distance(
                new Vector2(player.transform.position.x, player.transform.position.z),
                new Vector2(transform.position.x, transform.position.z));

            float dot = Vector3.Dot(mainCam.transform.forward, toBench.normalized);
            bool canInteract = flatDist <= interactDistance && (dot >= minLookDot || flatDist <= closeRangeOverride);

            if (canInteract)
            {
                if (!promptShown)
                {
                    promptShown = true;
                    hud?.SetInteractPrompt(true, "[E] Mở Trạm Chế Tạo");
                }

                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                {
                    BeginWorkbenchShop();
                }
            }
            else
            {
                HidePrompt();
            }
        }

        public void BeginWorkbenchShop()
        {
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam != null && !isFocusedOnWorkbench)
            {
                if (!isReturningCamera)
                {
                    savedCamLocalPos = mainCam.transform.localPosition;
                    savedCamLocalRot = mainCam.transform.localRotation;
                }
                isFocusedOnWorkbench = true;
                isReturningCamera = false;
                camPosVel = Vector3.zero;
            }

            HidePrompt();
            GameManager.Instance?.OpenUpgradePanel();
        }

        private void HidePrompt()
        {
            if (!promptShown)
                return;

            promptShown = false;
            hud?.SetInteractPrompt(false, string.Empty);
        }
    }
}
