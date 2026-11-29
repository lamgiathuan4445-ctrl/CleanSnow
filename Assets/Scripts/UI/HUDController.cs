using TMPro;
using UnityEngine;
using CleanSnow.Core;
using CleanSnow.Snow;
using CleanSnow.Upgrades;

namespace CleanSnow.UI
{
    /// <summary>
    /// Controls the Vietnamese top HUD, smooth bag slider tween, mission banner, and FPP center crosshair.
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

        private SnowContainer trackedSnowContainer;
        private string trackedContainerLabel = "Túi tuyết";
        private float targetBagRatio;
        private int lastCoins = -1;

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
        }

        private void Start()
        {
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
                snowPercentText.text = $"Tuyết đã dọn: {percent:F0}%";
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
                    missionText.text = "Nhiệm vụ: Hãy dọn tuyết để tìm Chìa khóa xe!";
                    break;
                case GameManager.MissionState.ReturnToCar:
                    missionText.text = "Nhiệm vụ: Đã có chìa khóa! Quay lại xe hơi!";
                    FeedbackManager.Instance?.PunchScale(missionText.transform, 1.18f, 0.24f);
                    break;
                case GameManager.MissionState.Completed:
                    missionText.text = "Hoàn thành! Xe đã sẵn sàng về nhà!";
                    break;
            }
        }
    }
}
