using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CleanSnow.Player;
using CleanSnow.UI;
using CleanSnow.Upgrades;

namespace CleanSnow.Core
{
    /// <summary>
    /// Automated Arctic 3D Fabricator & Supply Terminal inside ArcticWarehouse.
    /// Shows "[E] Truy cập Trạm Chế Tạo Tự Động" when approached, glides camera to frame the
    /// glowing 3D print chamber on the left half while opening Terminal OS on the right,
    /// rotates a live 3D hologram/model of hovered items inside the bay, and fires a cyan
    /// laser beam + spark burst when crafting/upgrading succeeds.
    /// </summary>
    public class FabricatorTerminal : MonoBehaviour
    {
        [Serializable]
        public struct PreviewModelEntry
        {
            public string itemIdPrefix;
            public GameObject modelPrefab;
            public Vector3 localEulerOffset;
            public float targetSize;
        }

        [Header("Interaction & Camera Focus")]
        [SerializeField] private Transform cameraFocusPoint;
        [SerializeField] private Transform previewAnchor;
        [SerializeField] private Transform laserEmitterTip;
        [SerializeField] private float interactDistance = 3.0f;
        [SerializeField] private float closeRangeOverride = 1.8f;
        [SerializeField] private float minLookDot = 0.25f;
        [SerializeField] private float cameraGlideTime = 0.35f;

        [Header("3D Print Laser & Sparks")]
        [SerializeField] private Light chamberLaserLight;
        [SerializeField] private Renderer laserBeamRenderer;
        [SerializeField] private ParticleSystem fabricationSparks;
        [SerializeField] private float baseChamberLightIntensity = 1.6f;

        [Header("Chamber 3D Preview Catalog")]
        [SerializeField] private PreviewModelEntry[] previewEntries;

        private PlayerController player;
        private Camera mainCam;
        private HUDController hud;
        private bool isFocusedOnTerminal;
        private bool isReturningCamera;
        private bool promptShown;

        private Vector3 savedCamLocalPos;
        private Quaternion savedCamLocalRot;
        private Vector3 camPosVel;

        private Transform previewSpinner;
        private readonly Dictionary<string, GameObject> cachedPreviews = new Dictionary<string, GameObject>();
        private string activePreviewId;
        private GameObject activePreviewGo;
        private GameObject fallbackHoloModule;
        private Coroutine laserBurstCoroutine;

        public bool IsPromptActive => promptShown;

        private void Awake()
        {
            EnsurePreviewSpinner();
            if (laserBeamRenderer != null)
                laserBeamRenderer.enabled = false;
            if (chamberLaserLight != null)
                chamberLaserLight.intensity = baseChamberLightIntensity;
        }

        private void OnEnable()
        {
            UpgradePanelUI.OnItemPreviewRequested += HandleItemPreviewRequested;
            UpgradePanelUI.OnItemCrafted += HandleItemCrafted;
        }

        private void OnDisable()
        {
            UpgradePanelUI.OnItemPreviewRequested -= HandleItemPreviewRequested;
            UpgradePanelUI.OnItemCrafted -= HandleItemCrafted;
        }

        private void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            mainCam = Camera.main;
            hud = FindFirstObjectByType<HUDController>();
            ShowDefaultEquippedPreview();
        }

        private void Update()
        {
            if (mainCam == null) mainCam = Camera.main;
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (hud == null) hud = FindFirstObjectByType<HUDController>();
            if (player == null || mainCam == null)
                return;

            RotateChamberPreview();

            GameManager gm = GameManager.Instance;
            bool shopOpen = gm != null && gm.IsUpgradePanelOpen;

            if (shopOpen && isFocusedOnTerminal)
            {
                HidePrompt();
                if (cameraFocusPoint != null)
                {
                    mainCam.transform.position = Vector3.SmoothDamp(
                        mainCam.transform.position,
                        cameraFocusPoint.position,
                        ref camPosVel,
                        cameraGlideTime * 0.45f,
                        Mathf.Infinity,
                        Time.unscaledDeltaTime);
                    mainCam.transform.rotation = Quaternion.Slerp(
                        mainCam.transform.rotation,
                        cameraFocusPoint.rotation,
                        Time.unscaledDeltaTime * 11f);
                }

                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                    gm.CloseUpgradePanel();
                return;
            }

            if (!shopOpen && isFocusedOnTerminal)
            {
                isFocusedOnTerminal = false;
                isReturningCamera = true;
                camPosVel = Vector3.zero;
            }

            if (isReturningCamera)
            {
                mainCam.transform.localPosition = Vector3.SmoothDamp(
                    mainCam.transform.localPosition,
                    savedCamLocalPos,
                    ref camPosVel,
                    cameraGlideTime * 0.35f,
                    Mathf.Infinity,
                    Time.unscaledDeltaTime);
                mainCam.transform.localRotation = Quaternion.Slerp(
                    mainCam.transform.localRotation,
                    savedCamLocalRot,
                    Time.unscaledDeltaTime * 16f);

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

            Vector3 toMachine = (transform.position + Vector3.up * 1.15f) - mainCam.transform.position;
            float flatDist = Vector2.Distance(
                new Vector2(player.transform.position.x, player.transform.position.z),
                new Vector2(transform.position.x, transform.position.z));

            float dot = Vector3.Dot(mainCam.transform.forward, toMachine.normalized);
            bool canInteract = flatDist <= interactDistance && (dot >= minLookDot || flatDist <= closeRangeOverride);

            if (canInteract)
            {
                if (!promptShown)
                {
                    promptShown = true;
                    hud?.SetInteractPrompt(true, "[E] Truy cập Trạm Chế Tạo Tự Động");
                }

                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                    BeginTerminalView();
            }
            else
            {
                HidePrompt();
            }
        }

        public void BeginTerminalView()
        {
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam != null && !isFocusedOnTerminal)
            {
                if (!isReturningCamera)
                {
                    savedCamLocalPos = mainCam.transform.localPosition;
                    savedCamLocalRot = mainCam.transform.localRotation;
                }
                isFocusedOnTerminal = true;
                isReturningCamera = false;
                camPosVel = Vector3.zero;
            }

            HidePrompt();
            ShowDefaultEquippedPreview();
            GameManager.Instance?.OpenUpgradePanel();
        }

        public void ShowPreview(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                ShowDefaultEquippedPreview();
                return;
            }

            EnsurePreviewSpinner();
            if (previewSpinner == null)
                return;

            string key = ResolveEntryKey(itemId);
            if (key == activePreviewId && activePreviewGo != null && activePreviewGo.activeSelf)
                return;

            if (activePreviewGo != null)
                activePreviewGo.SetActive(false);

            activePreviewId = key;
            activePreviewGo = GetOrCreatePreviewObject(key);
            if (activePreviewGo != null)
                activePreviewGo.SetActive(true);
        }

        public void PlayFabricationEffect()
        {
            if (!gameObject.activeInHierarchy)
                return;

            if (laserBurstCoroutine != null)
                StopCoroutine(laserBurstCoroutine);
            laserBurstCoroutine = StartCoroutine(FabricationLaserRoutine());
        }

        private void HandleItemPreviewRequested(string itemId)
        {
            ShowPreview(itemId);
        }

        private void HandleItemCrafted(string itemId)
        {
            ShowPreview(itemId);
            PlayFabricationEffect();
        }

        private void ShowDefaultEquippedPreview()
        {
            UpgradeManager mgr = UpgradeManager.Instance;
            if (mgr != null && mgr.CurrentTool != null && mgr.CurrentTool.toolId != "bare_hands")
            {
                ShowPreview($"tool_{mgr.CurrentTool.toolId}");
                return;
            }
            ShowPreview("tool_snow_shovel");
        }

        private void RotateChamberPreview()
        {
            if (previewSpinner == null)
                return;

            float t = Time.unscaledTime;
            previewSpinner.localRotation = Quaternion.Euler(0f, t * 38f, 0f);
            previewSpinner.localPosition = new Vector3(0f, Mathf.Sin(t * 2.2f) * 0.02f, 0f);
        }

        private void EnsurePreviewSpinner()
        {
            if (previewSpinner != null)
                return;

            Transform parentAnchor = previewAnchor != null ? previewAnchor : transform;
            Transform existing = parentAnchor.Find("PreviewSpinner");
            if (existing != null)
            {
                previewSpinner = existing;
                return;
            }

            GameObject go = new GameObject("PreviewSpinner");
            go.transform.SetParent(parentAnchor, false);
            previewSpinner = go.transform;
        }

        private string ResolveEntryKey(string itemId)
        {
            if (previewEntries != null)
            {
                for (int i = 0; i < previewEntries.Length; i++)
                {
                    string prefix = previewEntries[i].itemIdPrefix;
                    if (!string.IsNullOrEmpty(prefix) && itemId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        return prefix;
                }
            }
            return "__holo_upgrade__";
        }

        private GameObject GetOrCreatePreviewObject(string key)
        {
            if (cachedPreviews.TryGetValue(key, out GameObject existing) && existing != null)
                return existing;

            if (previewEntries != null)
            {
                for (int i = 0; i < previewEntries.Length; i++)
                {
                    PreviewModelEntry entry = previewEntries[i];
                    if (entry.itemIdPrefix == key && entry.modelPrefab != null)
                    {
                        GameObject inst = Instantiate(entry.modelPrefab, previewSpinner, false);
                        inst.name = "Preview_" + key;
                        StripInteractiveComponents(inst);
                        FitInsideChamber(inst, entry.targetSize > 0.05f ? entry.targetSize : 0.56f, entry.localEulerOffset);
                        cachedPreviews[key] = inst;
                        return inst;
                    }
                }
            }

            if (fallbackHoloModule == null)
                fallbackHoloModule = CreateHoloUpgradeModule(previewSpinner);
            cachedPreviews[key] = fallbackHoloModule;
            return fallbackHoloModule;
        }

        private static void StripInteractiveComponents(GameObject root)
        {
            foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                Destroy(mb);
            foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
                Destroy(col);
            foreach (Rigidbody rb in root.GetComponentsInChildren<Rigidbody>(true))
                Destroy(rb);
            foreach (Animator anim in root.GetComponentsInChildren<Animator>(true))
                Destroy(anim);
            foreach (Light lgt in root.GetComponentsInChildren<Light>(true))
                Destroy(lgt);
            foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
                Destroy(ps);
        }

        private static void FitInsideChamber(GameObject root, float targetDiameter, Vector3 eulerOffset)
        {
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.Euler(eulerOffset);
            root.transform.localScale = Vector3.one;

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return;

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);

            float maxExtent = Mathf.Max(0.05f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            float scale = targetDiameter / maxExtent;
            root.transform.localScale = Vector3.one * scale;

            // Recalculate world bounds after scaling and recenter onto spinner origin
            renderers = root.GetComponentsInChildren<Renderer>(true);
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);

            Vector3 spinnerWorld = root.transform.parent != null ? root.transform.parent.position : root.transform.position;
            root.transform.position += spinnerWorld - b.center;
        }

        private static GameObject CreateHoloUpgradeModule(Transform parent)
        {
            GameObject root = new GameObject("HoloUpgradeCore");
            root.transform.SetParent(parent, false);

            Material holoCyan = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            holoCyan.SetColor("_BaseColor", new Color(0.22f, 0.74f, 0.97f, 1f));
            holoCyan.EnableKeyword("_EMISSION");
            holoCyan.SetColor("_EmissionColor", new Color(0.22f, 0.74f, 0.97f, 1f) * 2.2f);
            holoCyan.SetFloat("_Metallic", 0.4f);
            holoCyan.SetFloat("_Smoothness", 0.75f);

            Material holoAmber = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            holoAmber.SetColor("_BaseColor", new Color(0.96f, 0.62f, 0.04f, 1f));
            holoAmber.EnableKeyword("_EMISSION");
            holoAmber.SetColor("_EmissionColor", new Color(0.96f, 0.62f, 0.04f, 1f) * 1.6f);
            holoAmber.SetFloat("_Metallic", 0.5f);
            holoAmber.SetFloat("_Smoothness", 0.65f);

            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = new Vector3(0.22f, 0.22f, 0.22f);
            core.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            core.GetComponent<Renderer>().sharedMaterial = holoCyan;

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(root.transform, false);
            ring.transform.localScale = new Vector3(0.40f, 0.025f, 0.40f);
            ring.transform.localRotation = Quaternion.Euler(22f, 0f, -15f);
            ring.GetComponent<Renderer>().sharedMaterial = holoAmber;

            return root;
        }

        private IEnumerator FabricationLaserRoutine()
        {
            if (laserBeamRenderer != null)
                laserBeamRenderer.enabled = true;

            if (fabricationSparks != null)
                fabricationSparks.Emit(32);

            float duration = 0.50f;
            float elapsed = 0f;
            Vector3 tipPos = laserEmitterTip != null
                ? laserEmitterTip.position
                : transform.TransformPoint(new Vector3(-0.35f, 1.63f, 0.02f));
            Vector3 anchorPos = previewAnchor != null
                ? previewAnchor.position
                : transform.TransformPoint(new Vector3(-0.35f, 0.90f, 0.02f));

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(elapsed / duration);
                float pulse = Mathf.Sin(p * Mathf.PI);

                if (chamberLaserLight != null)
                    chamberLaserLight.intensity = baseChamberLightIntensity + pulse * 4.8f;

                if (laserBeamRenderer != null)
                {
                    float sweepX = Mathf.Sin(p * Mathf.PI * 4f) * 0.14f;
                    Vector3 target = anchorPos + transform.right * sweepX;
                    Vector3 dir = target - tipPos;
                    float len = Mathf.Max(0.1f, dir.magnitude);
                    Transform bt = laserBeamRenderer.transform;
                    bt.position = tipPos + dir * 0.5f;
                    bt.up = dir.normalized;
                    bt.localScale = new Vector3(0.024f, len * 0.5f, 0.024f);
                }

                yield return null;
            }

            if (laserBeamRenderer != null)
                laserBeamRenderer.enabled = false;
            if (chamberLaserLight != null)
                chamberLaserLight.intensity = baseChamberLightIntensity;

            laserBurstCoroutine = null;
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
