using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using CleanSnow.Audio;
using CleanSnow.Player;
using CleanSnow.Snow;
using CleanSnow.UI;
using CleanSnow.Upgrades;
using CleanSnow.Vehicles;

namespace CleanSnow.Core
{
    /// <summary>
    /// Physical zone barrier + interactive Unlock Pad with 3D price signage and burst particles.
    /// Allows unlocking the next map zone with [E] when the player has enough Coins.
    /// </summary>
    public class ZoneUnlockGate : MonoBehaviour
    {
        [Header("Target Zone")]
        [SerializeField] private int targetZoneIndex = 1;

        [Header("Gate Hierarchy & Visuals")]
        [SerializeField] private GameObject barrierRoot;
        [SerializeField] private GameObject unlockPadVisualRoot;
        [SerializeField] private TMP_Text worldSignText;
        [SerializeField] private Renderer padGlowRenderer;
        [SerializeField] private Light padGlowLight;
        [SerializeField] private ParticleSystem iceBurstParticles;
        [SerializeField] private Transform interactAnchor;

        [Header("Interaction & Colors")]
        [SerializeField] private float interactRadius = 4.2f;
        [SerializeField] private Color affordableColor = new Color(0.18f, 0.92f, 0.56f, 1f);
        [SerializeField] private Color lockedColor = new Color(0.98f, 0.42f, 0.16f, 1f);

        private PlayerController playerController;
        private SnowPlowTruck plowTruck;
        private HUDController hudController;
        private MaterialPropertyBlock propBlock;

        private bool isUnlockedVisual;
        private bool wasPromptShown;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public int TargetZoneIndex => targetZoneIndex;

        private void Awake()
        {
            if (interactAnchor == null)
                interactAnchor = unlockPadVisualRoot != null ? unlockPadVisualRoot.transform : transform;

            propBlock = new MaterialPropertyBlock();
        }

        private void Start()
        {
            playerController = FindFirstObjectByType<PlayerController>();
            plowTruck = FindFirstObjectByType<SnowPlowTruck>(FindObjectsInactive.Include);
            hudController = FindFirstObjectByType<HUDController>();

            if (ZoneManager.Instance != null)
            {
                ZoneManager.Instance.OnZoneUnlocked += OnAnyZoneUnlocked;
                if (ZoneManager.Instance.IsZoneUnlocked(targetZoneIndex))
                    HandleUnlocked(playEffects: false);
            }

            if (UpgradeManager.Instance != null)
                UpgradeManager.Instance.OnCoinsChanged += OnCoinsChanged;

            RefreshSignAndGlow();
        }

        private void OnDestroy()
        {
            if (ZoneManager.Instance != null)
                ZoneManager.Instance.OnZoneUnlocked -= OnAnyZoneUnlocked;

            if (UpgradeManager.Instance != null)
                UpgradeManager.Instance.OnCoinsChanged -= OnCoinsChanged;
        }

        private void OnAnyZoneUnlocked(ZoneManager.SnowZoneData zone)
        {
            if (zone != null && zone.zoneIndex == targetZoneIndex)
                HandleUnlocked(playEffects: true);
        }

        private void OnCoinsChanged(int coins)
        {
            if (!isUnlockedVisual)
                RefreshSignAndGlow();
        }

        public void RefreshSignAndGlow()
        {
            if (isUnlockedVisual || ZoneManager.Instance == null)
                return;

            ZoneManager.SnowZoneData zone = ZoneManager.Instance.GetZone(targetZoneIndex);
            if (zone == null)
                return;

            int coins = UpgradeManager.Instance != null ? UpgradeManager.Instance.Coins : 0;
            bool canAfford = coins >= zone.unlockCost;

            if (worldSignText != null)
                worldSignText.text = $"{zone.zoneNameVi}\nMở khóa Khu {targetZoneIndex + 1} - {zone.unlockCost} Coins [E]";

            Color stateColor = canAfford ? affordableColor : lockedColor;
            if (padGlowRenderer != null)
            {
                if (propBlock == null)
                    propBlock = new MaterialPropertyBlock();

                padGlowRenderer.GetPropertyBlock(propBlock);
                propBlock.SetColor(BaseColorId, stateColor);
                propBlock.SetColor(ColorId, stateColor);
                propBlock.SetColor(EmissionColorId, stateColor * (canAfford ? 2.6f : 1.6f));
                padGlowRenderer.SetPropertyBlock(propBlock);
            }

            if (padGlowLight != null)
                padGlowLight.color = stateColor;
        }

        private void Update()
        {
            if (isUnlockedVisual || ZoneManager.Instance == null)
                return;

            bool uiLocked = GameManager.Instance != null && GameManager.Instance.IsGameplayInputLocked;
            bool drivingTruck = plowTruck != null && plowTruck.IsPlayerDriving;

            if (uiLocked || drivingTruck || playerController == null)
            {
                ClearPromptIfOwned();
                return;
            }

            Vector3 pPos = playerController.transform.position;
            Vector3 anchor = interactAnchor != null ? interactAnchor.position : transform.position;
            float dx = pPos.x - anchor.x;
            float dz = pPos.z - anchor.z;
            bool inRange = (dx * dx + dz * dz) <= interactRadius * interactRadius;

            if (!inRange)
            {
                ClearPromptIfOwned();
                return;
            }

            ZoneManager.SnowZoneData zone = ZoneManager.Instance.GetZone(targetZoneIndex);
            if (zone == null)
            {
                ClearPromptIfOwned();
                return;
            }

            int coins = UpgradeManager.Instance != null ? UpgradeManager.Instance.Coins : 0;
            bool canAfford = coins >= zone.unlockCost;

            if (hudController != null)
            {
                string prompt = canAfford
                    ? $"Nhấn [E] để mở khóa Khu {targetZoneIndex + 1} - {zone.unlockCost} Coins"
                    : $"Cần {zone.unlockCost} Coins để mở khóa Khu {targetZoneIndex + 1} (Hiện có: {coins})";
                hudController.SetInteractPrompt(true, prompt);
                wasPromptShown = true;
            }

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                ZoneManager.Instance.TryUnlockZone(targetZoneIndex);
        }

        private void HandleUnlocked(bool playEffects)
        {
            if (isUnlockedVisual)
                return;

            isUnlockedVisual = true;
            ClearPromptIfOwned();

            if (barrierRoot != null)
                barrierRoot.SetActive(false);

            if (unlockPadVisualRoot != null)
                unlockPadVisualRoot.SetActive(false);

            if (!playEffects)
                return;

            if (iceBurstParticles != null)
                iceBurstParticles.Play();

            if (SnowFlyEffectPool.Instance != null)
            {
                Vector3 gatePos = barrierRoot != null ? barrierRoot.transform.position : transform.position;
                SnowFlyEffectPool.Instance.PlaySnowBurst(gatePos, 24);
                SnowFlyEffectPool.Instance.PlaySnowBurst(gatePos + Vector3.left * 14f, 16);
                SnowFlyEffectPool.Instance.PlaySnowBurst(gatePos + Vector3.right * 14f, 16);
            }

            AudioManager.Instance?.PlayUpgradeBuy();
            FeedbackManager.Instance?.PlayCameraShake(0.025f, 0.35f);
        }

        private void ClearPromptIfOwned()
        {
            if (!wasPromptShown)
                return;

            wasPromptShown = false;
            if (hudController != null)
                hudController.SetInteractPrompt(false, string.Empty);
        }
    }
}
