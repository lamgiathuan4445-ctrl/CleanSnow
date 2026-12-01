using System.Collections;
using TMPro;
using UnityEngine;
using CleanSnow.Core;
using CleanSnow.Player;
using CleanSnow.Snow;
using CleanSnow.Upgrades;

namespace CleanSnow.UI
{
    /// <summary>
    /// Controls the crisp Dark Frosted Glass Vietnamese HUD, 0%-100% hero progress bar,
    /// cold survival feedback, and black-outlined FPP center crosshair.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [System.Serializable]
        public struct HotbarSlotWidgets
        {
            public UnityEngine.UI.Image background;
            public UnityEngine.UI.Image icon;
            public UnityEngine.UI.Image lockIcon;
            public TMP_Text keyLabel;
        }

        [Header("Top HUD")]
        [SerializeField] private TMP_Text snowPercentText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text bagText;
        [SerializeField] private UnityEngine.UI.Slider bagSlider;
        [SerializeField] private UnityEngine.UI.Image bagFillImage;
        [SerializeField] private TMP_Text toolNameText;
        [SerializeField] private TMP_Text heatBeaconCountText;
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
        [SerializeField] private Color bagNormalColor = new Color(0.878f, 0.949f, 0.996f, 1f); // #E0F2FE Ice White
        [SerializeField] private Color bagFullColor = new Color(0.961f, 0.620f, 0.043f, 1f);   // #F59E0B Safety Amber

        [Header("Temperature & Cold Survival")]
        [SerializeField] private PlayerTemperature playerTemperature;
        [SerializeField] private TMP_Text temperatureText;
        [SerializeField] private UnityEngine.UI.Slider temperatureSlider;
        [SerializeField] private UnityEngine.UI.Image temperatureFillImage;
        [SerializeField] private Color tempWarmColor = new Color(0.961f, 0.620f, 0.043f, 1f);     // #F59E0B Safety Amber
        [SerializeField] private Color tempCoolColor = new Color(0.220f, 0.741f, 0.973f, 1f);     // #38BDF8 Ice Cyan
        [SerializeField] private Color tempFreezingColor = new Color(0.937f, 0.267f, 0.267f, 1f); // #EF4444 Alert Red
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

        [Header("Hero Total Progress Bar & Event Banner")]
        [SerializeField] private UnityEngine.UI.Slider totalProgressSlider;
        [SerializeField] private UnityEngine.UI.Image totalProgressFillImage;
        [SerializeField] private Color progressNormalColor = new Color(0.220f, 0.741f, 0.973f, 1f);  // #38BDF8
        [SerializeField] private Color progressCompleteColor = new Color(0.063f, 0.725f, 0.506f, 1f); // #10B981
        [SerializeField] private GameObject eventBannerObject;
        [SerializeField] private TMP_Text eventBannerText;

        [Header("Achievements HUD Tracker & Toast")]
        [SerializeField] private TMP_Text achievementTrackerText;
        [SerializeField] private GameObject achievementToastRoot;
        [SerializeField] private TMP_Text achievementToastTitle;
        [SerializeField] private TMP_Text achievementToastDesc;

        [Header("Bottom-Right Tool Hotbar")]
        [SerializeField] private GameObject hotbarRoot;
        [SerializeField] private HotbarSlotWidgets[] hotbarSlots;
        [SerializeField] private Sprite hotbarActiveSprite;
        [SerializeField] private Sprite hotbarNormalSprite;
        [SerializeField] private Sprite hotbarLockedSprite;

        private SnowContainer trackedSnowContainer;
        private string trackedContainerLabel = "Túi tuyết";
        private float targetBagRatio;
        private float targetProgressRatio;
        private float targetTemperatureRatio = 1f;
        private float latestTemperature = 100f;
        private bool latestIsWarm = true;
        private double lastMoney = -1.0;
        private double displayedMoney;
        private string lastFormattedMoney = string.Empty;
        private float achievementToastTimer;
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
            {
                SnowGridManager.Instance.OnSnowProgressChanged += UpdateSnowProgress;
                SnowGridManager.Instance.OnMapCleared100Percent -= HandleMapCleared100Percent;
                SnowGridManager.Instance.OnMapCleared100Percent += HandleMapCleared100Percent;
            }

            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.OnMoneyChanged += UpdateMoney;
                UpgradeManager.Instance.OnUpgradesChanged += UpdateToolDisplay;
            }

            if (AchievementManager.Instance != null)
            {
                AchievementManager.Instance.OnTotalSnowballsChanged -= UpdateAchievementTracker;
                AchievementManager.Instance.OnTotalSnowballsChanged += UpdateAchievementTracker;
                AchievementManager.Instance.OnAchievementUnlocked -= HandleAchievementUnlocked;
                AchievementManager.Instance.OnAchievementUnlocked += HandleAchievementUnlocked;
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
        }

        private void Start()
        {
            if (SnowGridManager.Instance != null)
            {
                SnowGridManager.Instance.OnSnowProgressChanged -= UpdateSnowProgress;
                SnowGridManager.Instance.OnSnowProgressChanged += UpdateSnowProgress;
                SnowGridManager.Instance.OnMapCleared100Percent -= HandleMapCleared100Percent;
                SnowGridManager.Instance.OnMapCleared100Percent += HandleMapCleared100Percent;
                UpdateSnowProgress(SnowGridManager.Instance.ClearedPercent);
                if (totalProgressSlider != null)
                    totalProgressSlider.value = targetProgressRatio;
                if (totalProgressFillImage != null)
                    totalProgressFillImage.fillAmount = targetProgressRatio;
            }

            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.OnMoneyChanged -= UpdateMoney;
                UpgradeManager.Instance.OnMoneyChanged += UpdateMoney;
                UpgradeManager.Instance.OnUpgradesChanged -= UpdateToolDisplay;
                UpgradeManager.Instance.OnUpgradesChanged += UpdateToolDisplay;
                UpdateMoney(UpgradeManager.Instance.Money);
                UpdateToolDisplay();
            }
            StartCoroutine(DelayedToolHotbarSync());

            if (AchievementManager.Instance != null)
            {
                AchievementManager.Instance.OnTotalSnowballsChanged -= UpdateAchievementTracker;
                AchievementManager.Instance.OnTotalSnowballsChanged += UpdateAchievementTracker;
                AchievementManager.Instance.OnAchievementUnlocked -= HandleAchievementUnlocked;
                AchievementManager.Instance.OnAchievementUnlocked += HandleAchievementUnlocked;
                UpdateAchievementTracker(AchievementManager.Instance.TotalSnowballsDug);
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
                if (bagFillImage != null)
                    bagFillImage.fillAmount = targetBagRatio;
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
                if (temperatureFillImage != null)
                    temperatureFillImage.fillAmount = targetTemperatureRatio;
            }
        }

        private IEnumerator DelayedToolHotbarSync()
        {
            yield return null;
            UpdateToolDisplay();
            if (playerTemperature != null)
            {
                UpdateTemperature(playerTemperature.CurrentTemperature, playerTemperature.MaxTemperature, playerTemperature.IsInWarmZone);
                if (temperatureSlider != null) temperatureSlider.value = targetTemperatureRatio;
                if (temperatureFillImage != null) temperatureFillImage.fillAmount = targetTemperatureRatio;
            }
        }

        private void OnDisable()
        {
            if (SnowGridManager.Instance != null)
            {
                SnowGridManager.Instance.OnSnowProgressChanged -= UpdateSnowProgress;
                SnowGridManager.Instance.OnMapCleared100Percent -= HandleMapCleared100Percent;
            }

            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.OnMoneyChanged -= UpdateMoney;
                UpgradeManager.Instance.OnUpgradesChanged -= UpdateToolDisplay;
            }

            if (AchievementManager.Instance != null)
            {
                AchievementManager.Instance.OnTotalSnowballsChanged -= UpdateAchievementTracker;
                AchievementManager.Instance.OnAchievementUnlocked -= HandleAchievementUnlocked;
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
        }

        public void SetShopOpenMode(bool shopOpen)
        {
            Transform rootT = transform;
            Transform totalProgress = rootT.Find("TotalProgressPanel");
            if (totalProgress != null)
                totalProgress.gameObject.SetActive(!shopOpen);

            Transform controlsHint = rootT.Find("ControlsHintPanel");
            if (controlsHint != null)
                controlsHint.gameObject.SetActive(!shopOpen);

            if (openUpgradeButton != null)
                openUpgradeButton.gameObject.SetActive(!shopOpen);

            if (hotbarRoot != null)
                hotbarRoot.SetActive(!shopOpen);

            if (missionText != null && missionText.transform.parent != null && missionText.transform.parent != rootT)
                missionText.transform.parent.gameObject.SetActive(!shopOpen);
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
            if (bagSlider != null)
            {
                if (Mathf.Abs(bagSlider.value - targetBagRatio) > 0.001f)
                    bagSlider.value = Mathf.Lerp(bagSlider.value, targetBagRatio, Time.deltaTime * 14f);
                if (bagFillImage != null)
                    bagFillImage.fillAmount = bagSlider.value;
            }
            else if (bagFillImage != null)
            {
                bagFillImage.fillAmount = Mathf.Lerp(bagFillImage.fillAmount, targetBagRatio, Time.deltaTime * 14f);
            }

            if (temperatureSlider != null)
            {
                if (Mathf.Abs(temperatureSlider.value - targetTemperatureRatio) > 0.001f)
                    temperatureSlider.value = Mathf.Lerp(temperatureSlider.value, targetTemperatureRatio, Time.deltaTime * 12f);
                if (temperatureFillImage != null)
                    temperatureFillImage.fillAmount = temperatureSlider.value;
            }
            else if (temperatureFillImage != null)
            {
                temperatureFillImage.fillAmount = Mathf.Lerp(temperatureFillImage.fillAmount, targetTemperatureRatio, Time.deltaTime * 12f);
            }

            if (temperatureFillImage != null && latestTemperature < 25f)
            {
                float pulse = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6.5f));
                temperatureFillImage.color = Color.Lerp(tempFreezingColor * 0.65f, tempFreezingColor, pulse);
            }

            if (totalProgressSlider != null)
            {
                if (Mathf.Abs(totalProgressSlider.value - targetProgressRatio) > 0.001f)
                    totalProgressSlider.value = Mathf.Lerp(totalProgressSlider.value, targetProgressRatio, Time.deltaTime * 10f);
                if (totalProgressFillImage != null)
                    totalProgressFillImage.fillAmount = totalProgressSlider.value;
            }
            else if (totalProgressFillImage != null)
            {
                totalProgressFillImage.fillAmount = Mathf.Lerp(totalProgressFillImage.fillAmount, targetProgressRatio, Time.deltaTime * 10f);
            }

            if (lastMoney >= 0.0 && System.Math.Abs(displayedMoney - lastMoney) > 0.02 && coinsText != null)
            {
                double diff = System.Math.Abs(lastMoney - displayedMoney);
                double step = System.Math.Max(1.0, diff * 10.0) * Time.unscaledDeltaTime;
                if (displayedMoney < lastMoney)
                    displayedMoney = System.Math.Min(lastMoney, displayedMoney + step);
                else
                    displayedMoney = System.Math.Max(lastMoney, displayedMoney - step);

                string fmt = UpgradeManager.FormatMoney(displayedMoney);
                if (fmt != lastFormattedMoney)
                {
                    lastFormattedMoney = fmt;
                    coinsText.text = fmt;
                }
            }

            if (achievementToastTimer > 0f)
            {
                achievementToastTimer -= Time.unscaledDeltaTime;
                if (achievementToastTimer <= 0f && achievementToastRoot != null)
                    achievementToastRoot.SetActive(false);
            }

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
            float clamped = Mathf.Clamp(percent, 0f, 100f);
            targetProgressRatio = clamped / 100f;

            if (snowPercentText != null)
                snowPercentText.text = "TIẾN ĐỘ DỌN TUYẾT — " + clamped.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "%";

            if (totalProgressFillImage != null)
            {
                totalProgressFillImage.color = clamped >= 99.95f ? progressCompleteColor : progressNormalColor;
                totalProgressFillImage.fillAmount = targetProgressRatio;
            }
        }

        private void UpdateMoney(double money)
        {
            if (coinsText != null)
            {
                if (lastMoney < 0.0)
                {
                    displayedMoney = money;
                    lastFormattedMoney = UpgradeManager.FormatMoney(money);
                    coinsText.text = lastFormattedMoney;
                }
                else if (money > lastMoney + 0.001)
                {
                    FeedbackManager.Instance?.PunchScale(coinsText.transform, 1.15f, 0.16f);
                }
                else if (money < lastMoney - 0.001)
                {
                    displayedMoney = money;
                    lastFormattedMoney = UpgradeManager.FormatMoney(money);
                    coinsText.text = lastFormattedMoney;
                }
            }

            lastMoney = money;
        }

        private void UpdateAchievementTracker(long totalSnowballs)
        {
            if (achievementTrackerText == null || AchievementManager.Instance == null)
                return;

            if (AchievementManager.Instance.TryGetNextMilestone(out AchievementManager.MilestoneSpec next))
            {
                achievementTrackerText.text = $"Mốc tuyết: {AchievementManager.FormatCount(totalSnowballs)} / {AchievementManager.FormatCount(next.targetSnowballs)}";
            }
            else
            {
                achievementTrackerText.text = $"Huyền thoại: {AchievementManager.FormatCount(totalSnowballs)} / 6M cục!";
            }
        }

        private void HandleAchievementUnlocked(AchievementManager.MilestoneSpec milestone)
        {
            if (achievementToastRoot != null)
            {
                achievementToastRoot.SetActive(true);
                achievementToastTimer = 4.2f;
                if (achievementToastTitle != null)
                    achievementToastTitle.text = $"THÀNH TỰU: {milestone.titleVi.ToUpper()} (+{UpgradeManager.FormatMoney(milestone.rewardMoney)})";
                if (achievementToastDesc != null)
                    achievementToastDesc.text = milestone.descriptionVi;
                FeedbackManager.Instance?.PunchScale(achievementToastRoot.transform, 1.08f, 0.22f);
            }

            UpdateAchievementTracker(AchievementManager.Instance != null ? AchievementManager.Instance.TotalSnowballsDug : milestone.targetSnowballs);
        }

        private void UpdateBag(float current, float max)
        {
            int curInt = Mathf.FloorToInt(current + 0.001f);
            int maxInt = Mathf.RoundToInt(max);
            bool isFull = max > 0f && curInt >= maxInt;

            if (bagText != null)
                bagText.text = isFull
                    ? $"{trackedContainerLabel}: {curInt} / {maxInt} <color=#F59E0B>(ĐẦY)</color>"
                    : $"{trackedContainerLabel}: {curInt} / {maxInt}";

            targetBagRatio = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (bagFillImage != null)
                bagFillImage.color = isFull ? bagFullColor : bagNormalColor;

            if (bagFullHintObject != null)
                bagFullHintObject.SetActive(false);
        }

        private void UpdateToolDisplay()
        {
            if (UpgradeManager.Instance == null)
                return;

            if (toolNameText != null)
            {
                string toolName = UpgradeManager.Instance.CurrentTool != null
                    ? UpgradeManager.Instance.CurrentTool.displayNameVi
                    : "Tay không";
                toolNameText.text = $"Công cụ: {toolName}";
            }

            if (heatBeaconCountText != null)
            {
                int avail = UpgradeManager.Instance.HeatBeaconsAvailable;
                int purchased = UpgradeManager.Instance.HeatBeaconsPurchased;
                int maxCount = UpgradeManager.Instance.MaxHeatBeacons;
                heatBeaconCountText.text = purchased > 0
                    ? $"Cột sưởi [F]: {avail}/{purchased}"
                    : $"Cột sưởi [F]: 0/{maxCount}";
            }

            if (hotbarSlots != null)
            {
                for (int i = 0; i < hotbarSlots.Length; i++)
                {
                    HotbarSlotWidgets slot = hotbarSlots[i];
                    ToolData tool = UpgradeManager.Instance.GetTool(i);
                    bool unlocked = UpgradeManager.Instance.IsToolUnlocked(i);
                    bool equipped = UpgradeManager.Instance.IsToolEquipped(i);

                    if (slot.background != null)
                    {
                        slot.background.sprite = equipped
                            ? (hotbarActiveSprite != null ? hotbarActiveSprite : hotbarNormalSprite)
                            : (unlocked ? hotbarNormalSprite : (hotbarLockedSprite != null ? hotbarLockedSprite : hotbarNormalSprite));
                        slot.background.color = Color.white;

                        Vector2 bgPos = slot.background.rectTransform.anchoredPosition;
                        slot.background.rectTransform.anchoredPosition = new Vector2(bgPos.x, equipped ? 4f : 0f);
                    }

                    if (slot.icon != null)
                    {
                        if (tool != null && tool.icon != null)
                            slot.icon.sprite = tool.icon;
                        slot.icon.preserveAspect = true;
                        slot.icon.enabled = slot.icon.sprite != null;
                        slot.icon.color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                    }

                    if (slot.lockIcon != null)
                        slot.lockIcon.gameObject.SetActive(!unlocked);

                    if (slot.keyLabel != null)
                    {
                        slot.keyLabel.text = $"{i + 1}";
                        slot.keyLabel.color = equipped
                            ? new Color(0.961f, 0.620f, 0.043f, 1f)
                            : new Color(0.580f, 0.639f, 0.722f, 1f);
                    }
                }
            }
        }

        private void UpdateMission(GameManager.MissionState mission)
        {
            if (missionText == null)
                return;

            switch (mission)
            {
                case GameManager.MissionState.FindCarKey:
                    missionText.text = "Mục tiêu: Dọn Hành Tinh Băng & chạm mốc 6,000,000 cục tuyết!";
                    break;
                case GameManager.MissionState.KeySpawned:
                case GameManager.MissionState.ReturnToCar:
                    missionText.text = "TUYỆT ĐỈNH! Đã chinh phục Hành Tinh Băng!";
                    FeedbackManager.Instance?.PunchScale(missionText.transform, 1.18f, 0.24f);
                    break;
                case GameManager.MissionState.Completed:
                    missionText.text = "HOÀN THÀNH! Huyền Thoại 6 Triệu Cục Tuyết!";
                    break;
            }
        }

        public void ShowEventBanner(string message, float duration = 4.5f)
        {
            if (eventBannerObject == null || eventBannerText == null)
                return;

            eventBannerText.text = message;
            eventBannerObject.SetActive(true);
            eventBannerTimer = duration;
            FeedbackManager.Instance?.PunchScale(eventBannerObject.transform, 1.08f, 0.2f);
        }

        private void HandleMapCleared100Percent()
        {
            UpdateSnowProgress(100f);
            if (totalProgressSlider != null)
                totalProgressSlider.value = 1f;
            ShowEventBanner("CHÚC MỪNG! ĐÃ DỌN SẠCH 100% HÀNH TINH BĂNG!", 8.0f);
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
                if (current >= 50f)
                {
                    temperatureFillImage.color = Color.Lerp(tempCoolColor, tempWarmColor, Mathf.InverseLerp(50f, 100f, current));
                }
                else if (current >= 25f)
                {
                    temperatureFillImage.color = tempCoolColor;
                }
                else
                {
                    temperatureFillImage.color = tempFreezingColor;
                }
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
