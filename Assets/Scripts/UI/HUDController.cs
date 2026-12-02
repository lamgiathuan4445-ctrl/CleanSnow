using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CleanSnow.Core;
using CleanSnow.Player;
using CleanSnow.Snow;
using CleanSnow.Upgrades;

namespace CleanSnow.UI
{
    /// <summary>
    /// Layer 1 — Helmet Visor HUD (Retro-Industrial Arctic Stylized):
    /// Curved visor vignette corners, top rotating compass strip with station bearing,
    /// orange objective pill + 10 progress dots, bottom-left radial arc capacity & temperature gauge,
    /// bottom-center vector hotbar (1-5) + key legend, bottom-right cr currency, and 3D orange station waypoint.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [System.Serializable]
        public struct HotbarSlotWidgets
        {
            public Image background;
            public Image icon;
            public Image lockIcon;
            public TMP_Text keyLabel;
        }

        [Header("Layer 1 Visor Frame & Top Compass")]
        [SerializeField] private GameObject visorFrameOverlay;
        [SerializeField] private RectTransform compassTape;
        [SerializeField] private RectTransform compassWaypointMarker;
        [SerializeField] private TMP_Text compassWaypointDistText;
        [SerializeField] private TMP_Text objectivePillText;
        [SerializeField] private Image[] progressDots;

        [Header("Top/Legacy Progress & Currency")]
        [SerializeField] private TMP_Text snowPercentText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text bagText;
        [SerializeField] private Slider bagSlider;
        [SerializeField] private Image bagFillImage;
        [SerializeField] private TMP_Text toolNameText;
        [SerializeField] private TMP_Text heatBeaconCountText;
        [SerializeField] private TMP_Text missionText;
        [SerializeField] private GameObject bagFullHintObject;
        [SerializeField] private Button openUpgradeButton;

        [Header("Bottom-Left Curved Visor Gauge")]
        [SerializeField] private Image bagArcFillImage;
        [SerializeField] private Image tempArcFillImage;
        [SerializeField] private TMP_Text bagBigCountText;
        [SerializeField] private TMP_Text bagMaxCountText;
        [SerializeField] private TMP_Text activeToolSubText;
        [SerializeField] private float gaugeArcMaxFill = 0.36f;

        [Header("3D World Orange Waypoint")]
        [SerializeField] private Transform waypointTarget;
        [SerializeField] private RectTransform waypointMarkerRoot;
        [SerializeField] private TMP_Text waypointDistanceText;
        [SerializeField] private float waypointHideDistance = 11.5f;

        [Header("Crosshair")]
        [SerializeField] private GameObject crosshairRoot;
        [SerializeField] private Image crosshairDotImage;
        [SerializeField] private Image crosshairRingImage;
        [SerializeField] private Color crosshairDefaultColor = new Color(1f, 1f, 1f, 0.90f);
        [SerializeField] private Color crosshairSnowReadyColor = new Color(0.024f, 0.714f, 0.831f, 0.98f); // #06B6D4
        [SerializeField] private Color crosshairBagFullColor = new Color(0.918f, 0.345f, 0.047f, 0.98f);   // #EA580C

        [Header("Gameplay References")]
        [SerializeField] private SnowContainer playerSnowContainer;
        [SerializeField] private SnowClearerAgent playerClearer;

        [Header("Interact Prompt")]
        [SerializeField] private GameObject interactPromptObject;
        [SerializeField] private TMP_Text interactPromptText;

        [Header("Bag Bar Colors")]
        [SerializeField] private Color bagNormalColor = new Color(0.024f, 0.714f, 0.831f, 1f); // #06B6D4 Ice Cyan
        [SerializeField] private Color bagFullColor = new Color(0.918f, 0.345f, 0.047f, 1f);   // #EA580C Rescue Orange

        [Header("Temperature & Cold Survival")]
        [SerializeField] private PlayerTemperature playerTemperature;
        [SerializeField] private TMP_Text temperatureText;
        [SerializeField] private Slider temperatureSlider;
        [SerializeField] private Image temperatureFillImage;
        [SerializeField] private Color tempWarmColor = new Color(0.918f, 0.702f, 0.031f, 1f);     // #EAB308 Industrial Yellow
        [SerializeField] private Color tempCoolColor = new Color(0.024f, 0.714f, 0.831f, 1f);     // #06B6D4 Ice Cyan
        [SerializeField] private Color tempFreezingColor = new Color(0.918f, 0.345f, 0.047f, 1f); // #EA580C Safety Orange Alert
        [SerializeField] private Image frostVignetteImage;
        [SerializeField] private float frostStartThreshold = 35f;
        [SerializeField] private GameObject coldWarningBanner;
        [SerializeField] private TMP_Text coldWarningText;
        [SerializeField] private CanvasGroup coldWarningCanvasGroup;
        [SerializeField] private float criticalColdThreshold = 15f;

        [Header("Freeze Flash & Rescue Toast")]
        [SerializeField] private Image freezeFlashImage;
        [SerializeField] private GameObject freezeToastObject;
        [SerializeField] private TMP_Text freezeToastText;

        [Header("Hero Total Progress Bar & Event Banner")]
        [SerializeField] private Slider totalProgressSlider;
        [SerializeField] private Image totalProgressFillImage;
        [SerializeField] private Color progressNormalColor = new Color(0.024f, 0.714f, 0.831f, 1f);
        [SerializeField] private Color progressCompleteColor = new Color(0.063f, 0.725f, 0.506f, 1f);
        [SerializeField] private GameObject eventBannerObject;
        [SerializeField] private TMP_Text eventBannerText;

        [Header("Achievements HUD Tracker & Toast")]
        [SerializeField] private TMP_Text achievementTrackerText;
        [SerializeField] private GameObject achievementToastRoot;
        [SerializeField] private TMP_Text achievementToastTitle;
        [SerializeField] private TMP_Text achievementToastDesc;

        [Header("Bottom-Center Tool Hotbar (1-5)")]
        [SerializeField] private GameObject hotbarRoot;
        [SerializeField] private HotbarSlotWidgets[] hotbarSlots;
        [SerializeField] private Sprite hotbarActiveSprite;
        [SerializeField] private Sprite hotbarNormalSprite;
        [SerializeField] private Sprite hotbarLockedSprite;
        [SerializeField] private Sprite[] vectorHotbarIcons;

        private SnowContainer trackedSnowContainer;
        private string trackedContainerLabel = "Khoang tuyết";
        private float targetBagRatio;
        private float smoothedBagRatio;
        private float targetProgressRatio;
        private float targetTemperatureRatio = 1f;
        private float smoothedTempRatio = 1f;
        private float latestTemperature = 100f;
        private bool latestIsWarm = true;
        private double lastMoney = -1.0;
        private double displayedMoney;
        private string lastFormattedMoney = string.Empty;
        private float achievementToastTimer;
        private float toastHideTimer;
        private float eventBannerTimer;
        private Coroutine freezeFlashCoroutine;
        private Camera cachedMainCam;
        private RectTransform canvasRect;

        private void Awake()
        {
            canvasRect = transform as RectTransform;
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
            if (waypointTarget == null)
            {
                FabricatorTerminal term = FindFirstObjectByType<FabricatorTerminal>();
                if (term != null)
                    waypointTarget = term.transform;
            }

            if (SnowGridManager.Instance != null)
            {
                SnowGridManager.Instance.OnSnowProgressChanged -= UpdateSnowProgress;
                SnowGridManager.Instance.OnSnowProgressChanged += UpdateSnowProgress;
                SnowGridManager.Instance.OnMapCleared100Percent -= HandleMapCleared100Percent;
                SnowGridManager.Instance.OnMapCleared100Percent += HandleMapCleared100Percent;
                UpdateSnowProgress(SnowGridManager.Instance.ClearedPercent);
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
            }
        }

        private IEnumerator DelayedToolHotbarSync()
        {
            yield return null;
            UpdateToolDisplay();
            if (playerTemperature != null)
                UpdateTemperature(playerTemperature.CurrentTemperature, playerTemperature.MaxTemperature, playerTemperature.IsInWarmZone);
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
            if (visorFrameOverlay != null)
                visorFrameOverlay.SetActive(!shopOpen);

            Transform topCompass = rootT.Find("VisorCompassCluster");
            if (topCompass != null)
                topCompass.gameObject.SetActive(!shopOpen);

            Transform totalProgress = rootT.Find("TotalProgressPanel");
            if (totalProgress != null)
                totalProgress.gameObject.SetActive(!shopOpen);

            Transform controlsHint = rootT.Find("ControlsHintPanel");
            if (controlsHint != null)
                controlsHint.gameObject.SetActive(!shopOpen);

            Transform bottomLeftGauge = rootT.Find("VisorBottomLeftGauge");
            if (bottomLeftGauge != null)
                bottomLeftGauge.gameObject.SetActive(!shopOpen);

            Transform currencyBadge = rootT.Find("CurrencyPanel");
            if (currencyBadge != null)
                currencyBadge.gameObject.SetActive(!shopOpen);

            if (openUpgradeButton != null)
                openUpgradeButton.gameObject.SetActive(!shopOpen);

            if (hotbarRoot != null)
                hotbarRoot.SetActive(!shopOpen);

            if (waypointMarkerRoot != null && shopOpen)
                waypointMarkerRoot.gameObject.SetActive(false);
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
            trackedContainerLabel = string.IsNullOrEmpty(labelPrefix) ? "Khoang tuyết" : labelPrefix;

            if (trackedSnowContainer != null)
            {
                trackedSnowContainer.OnSnowChanged += UpdateBag;
                UpdateBag(trackedSnowContainer.CurrentSnow, trackedSnowContainer.MaxCapacity);
            }
        }

        private void Update()
        {
            if (cachedMainCam == null)
                cachedMainCam = Camera.main;

            float dt = Time.deltaTime;
            smoothedBagRatio = Mathf.Lerp(smoothedBagRatio, targetBagRatio, dt * 14f);
            smoothedTempRatio = Mathf.Lerp(smoothedTempRatio, targetTemperatureRatio, dt * 12f);

            if (bagArcFillImage != null)
                bagArcFillImage.fillAmount = Mathf.Clamp01(smoothedBagRatio) * gaugeArcMaxFill;

            if (tempArcFillImage != null)
                tempArcFillImage.fillAmount = Mathf.Clamp01(smoothedTempRatio) * gaugeArcMaxFill;

            if (bagSlider != null) bagSlider.value = smoothedBagRatio;
            if (bagFillImage != null) bagFillImage.fillAmount = smoothedBagRatio;
            if (temperatureSlider != null) temperatureSlider.value = smoothedTempRatio;
            if (temperatureFillImage != null) temperatureFillImage.fillAmount = smoothedTempRatio;

            if (latestTemperature < 25f)
            {
                float pulse = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6.5f));
                Color freezingCol = Color.Lerp(tempFreezingColor * 0.65f, tempFreezingColor, pulse);
                if (tempArcFillImage != null) tempArcFillImage.color = freezingCol;
                if (temperatureFillImage != null) temperatureFillImage.color = freezingCol;
            }

            if (totalProgressSlider != null)
                totalProgressSlider.value = Mathf.Lerp(totalProgressSlider.value, targetProgressRatio, dt * 10f);
            if (totalProgressFillImage != null)
                totalProgressFillImage.fillAmount = Mathf.Lerp(totalProgressFillImage.fillAmount, targetProgressRatio, dt * 10f);

            if (lastMoney >= 0.0 && System.Math.Abs(displayedMoney - lastMoney) > 0.02 && coinsText != null)
            {
                double diff = System.Math.Abs(lastMoney - displayedMoney);
                double step = System.Math.Max(1.0, diff * 10.0) * Time.unscaledDeltaTime;
                displayedMoney = displayedMoney < lastMoney
                    ? System.Math.Min(lastMoney, displayedMoney + step)
                    : System.Math.Max(lastMoney, displayedMoney - step);

                string fmt = FormatVisorCurrency(displayedMoney);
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

            UpdateCompassAndWaypoint();
            UpdateFrostAndColdFeedback();
            UpdateCrosshair();
        }

        private void UpdateCompassAndWaypoint()
        {
            bool inputLocked = GameManager.Instance != null && GameManager.Instance.IsGameplayInputLocked;
            if (cachedMainCam == null)
                return;

            float camYaw = cachedMainCam.transform.eulerAngles.y;
            if (compassTape != null)
            {
                // Compass tape spans 1080px for 540deg (2px/deg), repeating 0..360 so 0deg sits centered
                float wrapped = Mathf.Repeat(camYaw, 360f);
                compassTape.anchoredPosition = new Vector2(-wrapped * 2f, compassTape.anchoredPosition.y);
            }

            if (waypointTarget == null)
                return;

            Vector3 camPos = cachedMainCam.transform.position;
            Vector3 toTarget = (waypointTarget.position + Vector3.up * 1.4f) - camPos;
            float dist = toTarget.magnitude;

            if (compassWaypointMarker != null)
            {
                float targetYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
                float relYaw = Mathf.DeltaAngle(camYaw, targetYaw);
                compassWaypointMarker.anchoredPosition = new Vector2(Mathf.Clamp(relYaw * 2.1f, -165f, 165f), compassWaypointMarker.anchoredPosition.y);
                if (compassWaypointDistText != null)
                    compassWaypointDistText.text = $"{Mathf.RoundToInt(dist)}m";
            }

            if (waypointMarkerRoot != null)
            {
                bool showWaypoint = !inputLocked && dist > waypointHideDistance;
                if (waypointMarkerRoot.gameObject.activeSelf != showWaypoint)
                    waypointMarkerRoot.gameObject.SetActive(showWaypoint);

                if (showWaypoint && canvasRect != null)
                {
                    Vector3 vp = cachedMainCam.WorldToViewportPoint(waypointTarget.position + Vector3.up * 1.6f);
                    if (vp.z < 0f)
                    {
                        vp.x = 1f - vp.x;
                        vp.y = 0.08f;
                    }
                    vp.x = Mathf.Clamp(vp.x, 0.06f, 0.94f);
                    vp.y = Mathf.Clamp(vp.y, 0.14f, 0.84f);

                    Vector2 canvasSize = canvasRect.rect.size;
                    waypointMarkerRoot.anchoredPosition = new Vector2(
                        (vp.x - 0.5f) * canvasSize.x,
                        (vp.y - 0.5f) * canvasSize.y);

                    if (waypointDistanceText != null)
                        waypointDistanceText.text = $"Trạm In 3D • {Mathf.RoundToInt(dist)}m";
                }
            }
        }

        private void UpdateCrosshair()
        {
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

            string pctStr = clamped.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
            if (snowPercentText != null)
                snowPercentText.text = $"DỌN TUYẾT • {pctStr}%";
            if (objectivePillText != null)
                objectivePillText.text = $"DỌN TUYẾT HÀNH TINH BĂNG • {pctStr}%";

            if (progressDots != null && progressDots.Length > 0)
            {
                int litCount = Mathf.RoundToInt((clamped / 100f) * progressDots.Length);
                if (clamped > 0.1f && litCount == 0) litCount = 1;
                for (int i = 0; i < progressDots.Length; i++)
                {
                    if (progressDots[i] == null) continue;
                    progressDots[i].color = i < litCount
                        ? new Color(0.918f, 0.345f, 0.047f, 1f) // #EA580C active orange dot
                        : new Color(0.961f, 0.941f, 0.882f, 0.35f);
                }
            }

            if (totalProgressFillImage != null)
                totalProgressFillImage.color = clamped >= 99.95f ? progressCompleteColor : progressNormalColor;
        }

        private void UpdateMoney(double money)
        {
            if (coinsText != null)
            {
                if (lastMoney < 0.0)
                {
                    displayedMoney = money;
                    lastFormattedMoney = FormatVisorCurrency(money);
                    coinsText.text = lastFormattedMoney;
                }
                else if (money > lastMoney + 0.001)
                {
                    FeedbackManager.Instance?.PunchScale(coinsText.transform, 1.15f, 0.16f);
                }
                else if (money < lastMoney - 0.001)
                {
                    displayedMoney = money;
                    lastFormattedMoney = FormatVisorCurrency(money);
                    coinsText.text = lastFormattedMoney;
                }
            }

            lastMoney = money;
        }

        private static string FormatVisorCurrency(double money)
        {
            return $"{UpgradeManager.FormatMoney(money).Replace("$", string.Empty)} cr";
        }

        private void UpdateAchievementTracker(long totalSnowballs)
        {
            if (achievementTrackerText == null || AchievementManager.Instance == null)
                return;

            if (AchievementManager.Instance.TryGetNextMilestone(out AchievementManager.MilestoneSpec next))
                achievementTrackerText.text = $"Mốc: {AchievementManager.FormatCount(totalSnowballs)} / {AchievementManager.FormatCount(next.targetSnowballs)}";
            else
                achievementTrackerText.text = $"Huyền thoại: {AchievementManager.FormatCount(totalSnowballs)} / 6M";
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
            targetBagRatio = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (bagBigCountText != null)
            {
                bagBigCountText.text = curInt.ToString("N0");
                bagBigCountText.color = isFull ? bagFullColor : Color.white;
            }
            if (bagMaxCountText != null)
                bagMaxCountText.text = isFull ? $"/ {maxInt:N0} ĐẦY" : $"/ {maxInt:N0} cục";

            if (bagText != null)
                bagText.text = isFull
                    ? $"{trackedContainerLabel}: {curInt} / {maxInt} <color=#EA580C>(ĐẦY)</color>"
                    : $"{trackedContainerLabel}: {curInt} / {maxInt}";

            Color targetBarCol = isFull ? bagFullColor : bagNormalColor;
            if (bagArcFillImage != null) bagArcFillImage.color = targetBarCol;
            if (bagFillImage != null) bagFillImage.color = targetBarCol;

            if (bagFullHintObject != null)
                bagFullHintObject.SetActive(false);
        }

        private void UpdateToolDisplay()
        {
            if (UpgradeManager.Instance == null)
                return;

            string toolName = UpgradeManager.Instance.CurrentTool != null
                ? UpgradeManager.Instance.CurrentTool.displayNameVi
                : "Tay không";

            int avail = UpgradeManager.Instance.HeatBeaconsAvailable;
            int purchased = UpgradeManager.Instance.HeatBeaconsPurchased;
            int maxCount = UpgradeManager.Instance.MaxHeatBeacons;
            string beaconLabel = purchased > 0
                ? $"Cột sưởi [F]: {avail}/{purchased}"
                : $"Cột sưởi [F]: 0/{maxCount}";

            if (activeToolSubText != null)
                activeToolSubText.text = $"{toolName} • {beaconLabel}";
            if (toolNameText != null)
                toolNameText.text = toolName;
            if (heatBeaconCountText != null)
                heatBeaconCountText.text = beaconLabel;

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
                        slot.background.rectTransform.anchoredPosition = new Vector2(bgPos.x, equipped ? 5f : 0f);
                    }

                    if (slot.icon != null)
                    {
                        Sprite chosen = (vectorHotbarIcons != null && i < vectorHotbarIcons.Length && vectorHotbarIcons[i] != null)
                            ? vectorHotbarIcons[i]
                            : (tool != null ? tool.icon : null);
                        if (chosen != null)
                            slot.icon.sprite = chosen;
                        slot.icon.preserveAspect = true;
                        slot.icon.enabled = slot.icon.sprite != null;
                        slot.icon.color = unlocked ? Color.white : new Color(0.25f, 0.28f, 0.35f, 0.42f);
                    }

                    if (slot.lockIcon != null)
                        slot.lockIcon.gameObject.SetActive(!unlocked);

                    if (slot.keyLabel != null)
                    {
                        slot.keyLabel.text = $"{i + 1}";
                        slot.keyLabel.color = equipped
                            ? new Color(0.118f, 0.161f, 0.231f, 1f)
                            : new Color(0.392f, 0.455f, 0.545f, 1f);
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
                    missionText.text = "DỌN TUYẾT HÀNH TINH BĂNG • 0%";
                    break;
                case GameManager.MissionState.KeySpawned:
                case GameManager.MissionState.ReturnToCar:
                    missionText.text = "ĐÃ CHINH PHỤC HÀNH TINH BĂNG!";
                    FeedbackManager.Instance?.PunchScale(missionText.transform, 1.18f, 0.24f);
                    break;
                case GameManager.MissionState.Completed:
                    missionText.text = "HOÀN THÀNH • 6 TRIỆU CỤC TUYẾT!";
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
                temperatureText.text = isWarm ? $"Thân nhiệt: {pct}% (Ấm)" : $"Thân nhiệt: {pct}%";
            }

            Color col = current >= 50f
                ? Color.Lerp(tempCoolColor, tempWarmColor, Mathf.InverseLerp(50f, 100f, current))
                : (current >= 25f ? tempCoolColor : tempFreezingColor);

            if (tempArcFillImage != null) tempArcFillImage.color = col;
            if (temperatureFillImage != null) temperatureFillImage.color = col;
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
                    coldWarningText.text = "Quá lạnh! Mau quay về Trạm!";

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
                    ? $"{message}\n(Rơi mất {Mathf.RoundToInt(snowLost)} tuyết trong khoang)"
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
