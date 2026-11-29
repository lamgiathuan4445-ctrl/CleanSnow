using System.Collections;
using TMPro;
using UnityEngine;
using CleanSnow.Core;
using CleanSnow.Player;
using CleanSnow.Snow;
using CleanSnow.Upgrades;
using CleanSnow.Vehicles;

namespace CleanSnow.UI
{
    /// <summary>
    /// Controls the Vietnamese top HUD, smooth bag/zone sliders, mission banner,
    /// cold survival feedback, zone unlock/completion banners, and FPP center crosshair.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Top HUD")]
        [SerializeField] private TMP_Text snowPercentText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text bagText;
        [SerializeField] private UnityEngine.UI.Slider bagSlider;
        [SerializeField] private UnityEngine.UI.Image bagFillImage;
        [SerializeField] private TMP_Text toolNameText;
        [SerializeField] private TMP_Text missionText;
        [SerializeField] private GameObject bagFullHintObject;
        [SerializeField] private UnityEngine.UI.Button openUpgradeButton;

        [Header("Crosshair")]
        [SerializeField] private GameObject crosshairRoot;
        [SerializeField] private UnityEngine.UI.Image crosshairDotImage;
        [SerializeField] private UnityEngine.UI.Image crosshairRingImage;
        [SerializeField] private Color crosshairDefaultColor = new Color(1f, 1f, 1f, 0.85f);
        [SerializeField] private Color crosshairSnowReadyColor = new Color(0.22f, 0.78f, 0.98f, 0.95f);
        [SerializeField] private Color crosshairBagFullColor = new Color(0.98f, 0.45f, 0.09f, 0.95f);

        [Header("Gameplay References")]
        [SerializeField] private SnowContainer playerSnowContainer;
        [SerializeField] private SnowClearerAgent playerClearer;

        [Header("Interact Prompt (Stage 3)")]
        [SerializeField] private GameObject interactPromptObject;
        [SerializeField] private TMP_Text interactPromptText;

        [Header("Bag Bar Colors")]
        [SerializeField] private Color bagNormalColor = new Color(0.22f, 0.74f, 0.97f, 1f);
        [SerializeField] private Color bagFullColor = new Color(0.96f, 0.62f, 0.04f, 1f);

        [Header("Temperature & Cold Survival")]
        [SerializeField] private PlayerTemperature playerTemperature;
        [SerializeField] private TMP_Text temperatureText;
        [SerializeField] private UnityEngine.UI.Slider temperatureSlider;
        [SerializeField] private UnityEngine.UI.Image temperatureFillImage;
        [SerializeField] private Color tempWarmColor = new Color(0.98f, 0.56f, 0.14f, 1f);
        [SerializeField] private Color tempCoolColor = new Color(0.28f, 0.78f, 0.98f, 1f);
        [SerializeField] private Color tempFreezingColor = new Color(0.11f, 0.38f, 0.95f, 1f);
        [SerializeField] private UnityEngine.UI.Image frostVignetteImage;
        [SerializeField] private float frostStartThreshold = 35f;
        [SerializeField] private GameObject coldWarningBanner;
        [SerializeField] private TMP_Text coldWarningText;
        [SerializeField] private CanvasGroup coldWarningCanvasGroup;
        [SerializeField] private float criticalColdThreshold = 15f;
        [Header("Freeze Flash & Rescue Toast")]
        [SerializeField] private UnityEngine.UI.Image freezeFlashImage;
        [SerializeField] private GameObject freezeToastObject;
        [SerializeField] private TMP_Text freezeToastText;

        [Header("Zone Progress & Event Banner")]
        [SerializeField] private TMP_Text zoneProgressText;
        [SerializeField] private UnityEngine.UI.Slider zoneProgressSlider;
        [SerializeField] private UnityEngine.UI.Image zoneProgressFillImage;
        [SerializeField] private Color zoneNormalColor = new Color(0.22f, 0.78f, 0.98f, 1f);
        [SerializeField] private Color zoneCompleteColor = new Color(0.16f, 0.85f, 0.48f, 1f);
        [SerializeField] private GameObject eventBannerObject;
        [SerializeField] private TMP_Text eventBannerText;

        private SnowContainer trackedSnowContainer;
        private PlayerController playerController;
        private SnowPlowTruck snowPlowTruck;
        private string trackedContainerLabel = "Túi tuyết";
        private float targetBagRatio;
        private float targetZoneRatio;
        private float targetTemperatureRatio = 1f;
        private float latestTemperature = 100f;
        private bool latestIsWarm = true;
        private int lastCoins = -1;
        private float toastHideTimer;
        private float eventBannerTimer;
        private Coroutine freezeFlashCoroutine;

        private void Awake()
        {
            if (openUpgradeButton != null)
                openUpgradeButton.onClick.AddListener(() => GameManager.Instance?.OpenUpgradePanel());
        }

        private void OnEnable()
        {
            if (SnowGridManager.Instance != null)
                SnowGridManager.Instance.OnSnowProgressChanged += UpdateSnowProgress;

            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.OnCoinsChanged += UpdateCoins;
                UpgradeManager.Instance.OnUpgradesChanged += UpdateToolDisplay;
            }

            if (trackedSnowContainer == null)
                trackedSnowContainer = playerSnowContainer;

            if (trackedSnowContainer != null)
                trackedSnowContainer.OnSnowChanged += UpdateBag;

            if (GameManager.Instance != null)
                GameManager.Instance.OnMissionChanged += UpdateMission;

            if (playerTemperature == null)
                playerTemperature = FindFirstObjectByType<PlayerTemperature>();

            if (playerTemperature != null)
            {
                playerTemperature.OnTemperatureChanged -= UpdateTemperature;
                playerTemperature.OnTemperatureChanged += UpdateTemperature;
                playerTemperature.OnPlayerFrozen -= HandlePlayerFrozen;
                playerTemperature.OnPlayerFrozen += HandlePlayerFrozen;
            }

            if (ZoneManager.Instance != null)
            {
                ZoneManager.Instance.OnZoneUnlocked -= HandleZoneUnlocked;
                ZoneManager.Instance.OnZoneUnlocked += HandleZoneUnlocked;
                ZoneManager.Instance.OnZoneProgressChanged -= HandleZoneProgressChanged;
                ZoneManager.Instance.OnZoneProgressChanged += HandleZoneProgressChanged;
                ZoneManager.Instance.OnZoneCompleted -= HandleZoneCompleted;
                ZoneManager.Instance.OnZoneCompleted += HandleZoneCompleted;
                ZoneManager.Instance.OnAllZonesCompleted -= HandleAllZonesCompleted;
                ZoneManager.Instance.OnAllZonesCompleted += HandleAllZonesCompleted;
            }
        }

        private void Start()
        {
            playerController = FindFirstObjectByType<PlayerController>();
            snowPlowTruck = FindFirstObjectByType<SnowPlowTruck>(FindObjectsInactive.Include);

            if (SnowGridManager.Instance != null)
            {
                SnowGridManager.Instance.OnSnowProgressChanged -= UpdateSnowProgress;
                SnowGridManager.Instance.OnSnowProgressChanged += UpdateSnowProgress;
                UpdateSnowProgress(SnowGridManager.Instance.ClearedPercent);
            }

            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.OnCoinsChanged -= UpdateCoins;
                UpgradeManager.Instance.OnCoinsChanged += UpdateCoins;
                UpgradeManager.Instance.OnUpgradesChanged -= UpdateToolDisplay;
                UpgradeManager.Instance.OnUpgradesChanged += UpdateToolDisplay;
                UpdateCoins(UpgradeManager.Instance.Coins);
                UpdateToolDisplay();
            }

            if (trackedSnowContainer == null)
                trackedSnowContainer = playerSnowContainer;

            if (trackedSnowContainer != null)
            {
                trackedSnowContainer.OnSnowChanged -= UpdateBag;
                trackedSnowContainer.OnSnowChanged += UpdateBag;
                UpdateBag(trackedSnowContainer.CurrentSnow, trackedSnowContainer.MaxCapacity);
                if (bagSlider != null)
                    bagSlider.value = targetBagRatio;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnMissionChanged -= UpdateMission;
                GameManager.Instance.OnMissionChanged += UpdateMission;
                UpdateMission(GameManager.Instance.CurrentMission);
            }

            if (playerTemperature == null)
                playerTemperature = FindFirstObjectByType<PlayerTemperature>();

            if (playerTemperature != null)
            {
                playerTemperature.OnTemperatureChanged -= UpdateTemperature;
                playerTemperature.OnTemperatureChanged += UpdateTemperature;
                playerTemperature.OnPlayerFrozen -= HandlePlayerFrozen;
                playerTemperature.OnPlayerFrozen += HandlePlayerFrozen;
                UpdateTemperature(playerTemperature.CurrentTemperature, playerTemperature.MaxTemperature, playerTemperature.IsInWarmZone);
                if (temperatureSlider != null)
                    temperatureSlider.value = targetTemperatureRatio;
            }

            if (ZoneManager.Instance != null)
            {
                ZoneManager.Instance.OnZoneUnlocked -= HandleZoneUnlocked;
                ZoneManager.Instance.OnZoneUnlocked += HandleZoneUnlocked;
                ZoneManager.Instance.OnZoneProgressChanged -= HandleZoneProgressChanged;
                ZoneManager.Instance.OnZoneProgressChanged += HandleZoneProgressChanged;
                ZoneManager.Instance.OnZoneCompleted -= HandleZoneCompleted;
                ZoneManager.Instance.OnZoneCompleted += HandleZoneCompleted;
                ZoneManager.Instance.OnAllZonesCompleted -= HandleAllZonesCompleted;
                ZoneManager.Instance.OnAllZonesCompleted += HandleAllZonesCompleted;
            }

            RefreshCurrentZoneDisplay(immediate: true);
        }

        private void OnDisable()
        {
            if (SnowGridManager.Instance != null)
                SnowGridManager.Instance.OnSnowProgressChanged -= UpdateSnowProgress;

            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.OnCoinsChanged -= UpdateCoins;
                UpgradeManager.Instance.OnUpgradesChanged -= UpdateToolDisplay;
            }

            if (trackedSnowContainer != null)
                trackedSnowContainer.OnSnowChanged -= UpdateBag;

            if (GameManager.Instance != null)
                GameManager.Instance.OnMissionChanged -= UpdateMission;

            if (playerTemperature != null)
            {
                playerTemperature.OnTemperatureChanged -= UpdateTemperature;
                playerTemperature.OnPlayerFrozen -= HandlePlayerFrozen;
            }

            if (ZoneManager.Instance != null)
            {
                ZoneManager.Instance.OnZoneUnlocked -= HandleZoneUnlocked;
                ZoneManager.Instance.OnZoneProgressChanged -= HandleZoneProgressChanged;
                ZoneManager.Instance.OnZoneCompleted -= HandleZoneCompleted;
                ZoneManager.Instance.OnAllZonesCompleted -= HandleAllZonesCompleted;
            }
        }

        public void SetInteractPrompt(bool visible, string text)
        {
            if (interactPromptObject != null)
                interactPromptObject.SetActive(visible);

            if (interactPromptText != null && visible)
                interactPromptText.text = text;
        }

        public void SetTrackedSnowContainer(SnowContainer container, string labelPrefix)
        {
            if (trackedSnowContainer != null)
                trackedSnowContainer.OnSnowChanged -= UpdateBag;

            trackedSnowContainer = container != null ? container : playerSnowContainer;
            trackedContainerLabel = string.IsNullOrEmpty(labelPrefix) ? "Túi tuyết" : labelPrefix;

            if (trackedSnowContainer != null)
            {
                trackedSnowContainer.OnSnowChanged += UpdateBag;
                UpdateBag(trackedSnowContainer.CurrentSnow, trackedSnowContainer.MaxCapacity);
                if (bagSlider != null)
                    bagSlider.value = targetBagRatio;
            }
        }

        private void Update()
        {
            if (bagSlider != null && Mathf.Abs(bagSlider.value - targetBagRatio) > 0.001f)
                bagSlider.value = Mathf.Lerp(bagSlider.value, targetBagRatio, Time.deltaTime * 14f);

            if (temperatureSlider != null && Mathf.Abs(temperatureSlider.value - targetTemperatureRatio) > 0.001f)
                temperatureSlider.value = Mathf.Lerp(temperatureSlider.value, targetTemperatureRatio, Time.deltaTime * 12f);

            if (zoneProgressSlider != null && Mathf.Abs(zoneProgressSlider.value - targetZoneRatio) > 0.001f)
                zoneProgressSlider.value = Mathf.Lerp(zoneProgressSlider.value, targetZoneRatio, Time.deltaTime * 12f);

            RefreshCurrentZoneDisplay(immediate: false);
            UpdateFrostAndColdFeedback();

            bool showCrosshair = GameManager.Instance == null || !GameManager.Instance.IsGameplayInputLocked;
            if (crosshairRoot != null && crosshairRoot.activeSelf != showCrosshair)
                crosshairRoot.SetActive(showCrosshair);

            if (!showCrosshair || playerClearer == null)
                return;

            bool bagFull = playerSnowContainer != null && playerSnowContainer.IsFull;
            Color targetColor = crosshairDefaultColor;
            float targetScale = 1f;

            if (bagFull && playerClearer.IsAimingAtValidGround)
            {
                targetColor = crosshairBagFullColor;
                targetScale = 1.15f;
            }
            else if (playerClearer.IsAimingAtSnow)
            {
                targetColor = crosshairSnowReadyColor;
                targetScale = playerClearer.UseConeClearing ? 1.40f : 1.25f;
            }

            if (crosshairDotImage != null)
                crosshairDotImage.color = targetColor;

            if (crosshairRingImage != null)
            {
                crosshairRingImage.color = targetColor;
                crosshairRingImage.rectTransform.localScale = Vector3.Lerp(
                    crosshairRingImage.rectTransform.localScale,
                    Vector3.one * targetScale,
                    Time.deltaTime * 14f);
            }
        }

        private void UpdateSnowProgress(float percent)
        {
            if (snowPercentText != null)
                snowPercentText.text = $"Tổng tuyết đã dọn: {percent:F1}%";
        }

        private void UpdateCoins(int coins)
        {
            if (coinsText != null)
            {
                coinsText.text = $"Tiền: {coins} Xu";
                if (lastCoins >= 0 && coins > lastCoins)
                    FeedbackManager.Instance?.PunchScale(coinsText.transform, 1.15f, 0.16f);
            }

            lastCoins = coins;
        }

        private void UpdateBag(float current, float max)
        {
            if (bagText != null)
                bagText.text = $"{trackedContainerLabel}: {Mathf.RoundToInt(current)} / {Mathf.RoundToInt(max)}";

            targetBagRatio = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            bool isFull = max > 0f && current >= max - 0.01f;
            if (bagFillImage != null)
                bagFillImage.color = isFull ? bagFullColor : bagNormalColor;

            if (bagFullHintObject != null)
                bagFullHintObject.SetActive(isFull);
        }

        private void UpdateToolDisplay()
        {
            if (toolNameText == null || UpgradeManager.Instance == null)
                return;

            string toolName = UpgradeManager.Instance.CurrentTool != null
                ? UpgradeManager.Instance.CurrentTool.displayNameVi
                : "Tay không";
            toolNameText.text = $"Công cụ: {toolName}";
        }

        private void UpdateMission(GameManager.MissionState mission)
        {
            if (missionText == null)
                return;

            switch (mission)
            {
                case GameManager.MissionState.FindCarKey:
                    missionText.text = "Nhiệm vụ: Mở khóa 4 khu và dọn sạch 100% tuyết để nhận Chìa khóa xe!";
                    break;
                case GameManager.MissionState.KeySpawned:
                    missionText.text = "Tuyệt vời! Đã dọn 100% tuyết — Hãy nhặt Chìa khóa xe phát sáng trước Xe hơi!";
                    FeedbackManager.Instance?.PunchScale(missionText.transform, 1.18f, 0.24f);
                    break;
                case GameManager.MissionState.ReturnToCar:
                    missionText.text = "Nhiệm vụ: Đã có chìa khóa! Quay lại chạm vào Xe hơi!";
                    FeedbackManager.Instance?.PunchScale(missionText.transform, 1.18f, 0.24f);
                    break;
                case GameManager.MissionState.Completed:
                    missionText.text = "Hoàn thành! Xe đã sẵn sàng về nhà!";
                    break;
            }
        }

        public void ShowEventBanner(string message, float duration = 4.0f)
        {
            if (eventBannerObject == null || eventBannerText == null)
                return;

            eventBannerText.text = message;
            eventBannerObject.SetActive(true);
            eventBannerTimer = duration;
            FeedbackManager.Instance?.PunchScale(eventBannerObject.transform, 1.08f, 0.2f);
        }

        private void HandleZoneUnlocked(ZoneManager.SnowZoneData zone)
        {
            if (zone != null)
                ShowEventBanner($"Đã mở khóa {zone.zoneNameVi}! (Hệ số tiền x{zone.coinValueMultiplier:0.#})", 4.0f);
            RefreshCurrentZoneDisplay(immediate: false);
        }

        private void HandleZoneProgressChanged(ZoneManager.SnowZoneData zone)
        {
            RefreshCurrentZoneDisplay(immediate: false);
        }

        private void HandleZoneCompleted(ZoneManager.SnowZoneData zone)
        {
            if (zone == null)
                return;

            string bonusNote = zone.completionBonusCoins > 0 ? $" Thưởng +{zone.completionBonusCoins} Xu!" : string.Empty;
            ShowEventBanner($"Hoàn thành {zone.zoneNameVi} (100%)!{bonusNote}", 4.5f);
            RefreshCurrentZoneDisplay(immediate: true);
        }

        private void HandleAllZonesCompleted()
        {
            ShowEventBanner("Tuyệt vời! Đã dọn sạch 100% tuyết — Chìa khóa xe đã xuất hiện!", 6.5f);
            RefreshCurrentZoneDisplay(immediate: true);
        }

        private void RefreshCurrentZoneDisplay(bool immediate)
        {
            if (ZoneManager.Instance == null || zoneProgressText == null)
                return;

            Vector3 activePos = Vector3.zero;
            if (snowPlowTruck != null && snowPlowTruck.IsPlayerDriving)
                activePos = snowPlowTruck.transform.position;
            else if (playerController != null)
                activePos = playerController.transform.position;

            int idx = ZoneManager.Instance.GetPlayerCurrentZoneIndex(activePos);
            ZoneManager.SnowZoneData zone = ZoneManager.Instance.GetZone(idx);
            if (zone == null)
                return;

            float pct = zone.ClearedPercent;
            zoneProgressText.text = zone.isCompleted
                ? $"Khu hiện tại ({zone.shortLabelVi}): 100% (Xong)"
                : $"Khu hiện tại ({zone.shortLabelVi}): {pct:F0}%";

            targetZoneRatio = Mathf.Clamp01(pct / 100f);
            if (immediate && zoneProgressSlider != null)
                zoneProgressSlider.value = targetZoneRatio;

            if (zoneProgressFillImage != null)
                zoneProgressFillImage.color = zone.isCompleted ? zoneCompleteColor : zoneNormalColor;
        }

        private void UpdateTemperature(float current, float max, bool isWarm)
        {
            latestTemperature = current;
            latestIsWarm = isWarm;
            targetTemperatureRatio = max > 0.001f ? Mathf.Clamp01(current / max) : 0f;

            if (temperatureText != null)
            {
                int pct = Mathf.Clamp(Mathf.RoundToInt(current), 0, 100);
                temperatureText.text = isWarm ? $"Thân nhiệt: {pct}% (Ấm áp)" : $"Thân nhiệt: {pct}%";
            }

            if (temperatureFillImage != null)
            {
                Color targetColor = current >= 55f
                    ? Color.Lerp(tempCoolColor, tempWarmColor, Mathf.InverseLerp(55f, 100f, current))
                    : Color.Lerp(tempFreezingColor, tempCoolColor, Mathf.InverseLerp(0f, 55f, current));
                temperatureFillImage.color = targetColor;
            }
        }

        private void UpdateFrostAndColdFeedback()
        {
            bool inputLocked = GameManager.Instance != null && GameManager.Instance.IsGameplayInputLocked;

            if (frostVignetteImage != null)
            {
                float frostT = Mathf.InverseLerp(frostStartThreshold, 0f, latestTemperature);
                float pulse = (!latestIsWarm && latestTemperature <= criticalColdThreshold)
                    ? 0.08f * Mathf.Sin(Time.unscaledTime * 5f)
                    : 0f;
                float targetAlpha = inputLocked ? 0f : Mathf.Clamp01(frostT * 0.85f + (frostT > 0.01f ? pulse : 0f));

                Color c = frostVignetteImage.color;
                c.a = Mathf.Lerp(c.a, targetAlpha, Time.unscaledDeltaTime * 8f);
                frostVignetteImage.color = c;
            }

            bool showCriticalWarning = !inputLocked && !latestIsWarm && latestTemperature <= criticalColdThreshold;
            if (coldWarningBanner != null && coldWarningBanner.activeSelf != showCriticalWarning)
                coldWarningBanner.SetActive(showCriticalWarning);

            if (showCriticalWarning)
            {
                if (coldWarningText != null)
                    coldWarningText.text = "Quá lạnh! Mau quay về nhà kho!";

                if (coldWarningCanvasGroup != null)
                    coldWarningCanvasGroup.alpha = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5.2f));
            }

            if (toastHideTimer > 0f)
            {
                toastHideTimer -= Time.unscaledDeltaTime;
                if (toastHideTimer <= 0f && freezeToastObject != null)
                    freezeToastObject.SetActive(false);
            }

            if (eventBannerTimer > 0f)
            {
                eventBannerTimer -= Time.unscaledDeltaTime;
                if (eventBannerTimer <= 0f && eventBannerObject != null)
                    eventBannerObject.SetActive(false);
            }
        }

        private void HandlePlayerFrozen(float snowLost, string message)
        {
            if (freezeToastObject != null)
                freezeToastObject.SetActive(true);

            if (freezeToastText != null)
            {
                freezeToastText.text = snowLost > 0.05f
                    ? $"{message}\n(Rơi mất {Mathf.RoundToInt(snowLost)} tuyết trong túi)"
                    : message;
            }

            toastHideTimer = 3.5f;

            if (freezeFlashImage != null)
            {
                if (freezeFlashCoroutine != null)
                    StopCoroutine(freezeFlashCoroutine);
                freezeFlashCoroutine = StartCoroutine(FreezeFlashRoutine());
            }
        }

        private IEnumerator FreezeFlashRoutine()
        {
            freezeFlashImage.gameObject.SetActive(true);
            float duration = 1.0f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(elapsed / duration);
                float alpha = p < 0.35f
                    ? Mathf.Lerp(0f, 0.88f, p / 0.35f)
                    : Mathf.Lerp(0.88f, 0f, (p - 0.35f) / 0.65f);

                Color c = freezeFlashImage.color;
                c.a = alpha;
                freezeFlashImage.color = c;
                yield return null;
            }

            Color endColor = freezeFlashImage.color;
            endColor.a = 0f;
            freezeFlashImage.color = endColor;
            freezeFlashImage.gameObject.SetActive(false);
            freezeFlashCoroutine = null;
        }
    }
}
