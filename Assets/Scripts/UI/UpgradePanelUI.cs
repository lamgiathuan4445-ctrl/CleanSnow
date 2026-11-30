using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CleanSnow.AI;
using CleanSnow.Core;
using CleanSnow.Upgrades;

namespace CleanSnow.UI
{
    /// <summary>
    /// Dark Frosted Glass 3-Tab Upgrade Shop UI:
    /// Tab 0: Tools (5-tier equip/unlock), Tab 1: Character Stats, Tab 2: Automation & Heat Beacons.
    /// </summary>
    public class UpgradePanelUI : MonoBehaviour
    {
        [Serializable]
        public struct ToolRowWidgets
        {
            public Button actionButton;
            public TMP_Text nameText;
            public TMP_Text statsText;
            public TMP_Text buttonLabelText;
            public Image buttonBgImage;
        }

        [Serializable]
        public struct StatRowWidgets
        {
            public StatUpgradeType type;
            public Button actionButton;
            public TMP_Text titleText;
            public TMP_Text detailText;
            public TMP_Text priceText;
            public Slider levelSlider;
        }

        [Header("Root & Header")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text currentCoinsText;
        [SerializeField] private Button closeButton;

        [Header("Tab Buttons & Content Containers")]
        [SerializeField] private Button tabToolsButton;
        [SerializeField] private Button tabCharacterButton;
        [SerializeField] private Button tabAutomationButton;
        [SerializeField] private Image tabToolsBg;
        [SerializeField] private Image tabCharacterBg;
        [SerializeField] private Image tabAutomationBg;
        [SerializeField] private GameObject contentTools;
        [SerializeField] private GameObject contentCharacter;
        [SerializeField] private GameObject contentAutomation;

        [Header("Tab 1: Digging Tools (5 Tiers)")]
        [SerializeField] private ToolRowWidgets[] toolRows;

        [Header("Tab 2: Character & Thermal Suit")]
        [SerializeField] private StatRowWidgets[] statRows;

        [Header("Tab 3: Automation & Portable Heater")]
        [SerializeField] private Button robotButton;
        [SerializeField] private TMP_Text robotTitleText;
        [SerializeField] private TMP_Text robotDescText;
        [SerializeField] private TMP_Text robotPriceText;
        [SerializeField] private Slider robotSlider;

        [SerializeField] private Button robotUpgradeButton;
        [SerializeField] private TMP_Text robotUpgradeTitleText;
        [SerializeField] private TMP_Text robotUpgradeDescText;
        [SerializeField] private TMP_Text robotUpgradePriceText;
        [SerializeField] private Slider robotUpgradeSlider;

        [SerializeField] private Button heatBeaconButton;
        [SerializeField] private TMP_Text heatBeaconTitleText;
        [SerializeField] private TMP_Text heatBeaconDescText;
        [SerializeField] private TMP_Text heatBeaconPriceText;
        [SerializeField] private Slider heatBeaconSlider;

        private int activeTabIndex;

        private static readonly Color TabActiveColor = new Color(0.008f, 0.518f, 0.780f, 1f);
        private static readonly Color TabInactiveColor = new Color(0.118f, 0.161f, 0.231f, 0.92f);
        private static readonly Color BtnEquippedColor = new Color(0.063f, 0.725f, 0.506f, 0.95f);
        private static readonly Color BtnEquipReadyColor = new Color(0.024f, 0.714f, 0.831f, 1f);
        private static readonly Color BtnBuyReadyColor = new Color(0.086f, 0.639f, 0.290f, 1f);
        private static readonly Color BtnDisabledColor = new Color(0.200f, 0.255f, 0.333f, 0.90f);

        private void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(() => GameManager.Instance?.CloseUpgradePanel());

            if (tabToolsButton != null) tabToolsButton.onClick.AddListener(() => SelectTab(0));
            if (tabCharacterButton != null) tabCharacterButton.onClick.AddListener(() => SelectTab(1));
            if (tabAutomationButton != null) tabAutomationButton.onClick.AddListener(() => SelectTab(2));

            if (toolRows != null)
            {
                for (int i = 0; i < toolRows.Length; i++)
                {
                    int idx = i;
                    if (toolRows[i].actionButton != null)
                        toolRows[i].actionButton.onClick.AddListener(() => OnClickToolRow(idx));
                }
            }

            if (statRows != null)
            {
                for (int i = 0; i < statRows.Length; i++)
                {
                    StatUpgradeType t = statRows[i].type;
                    Button b = statRows[i].actionButton;
                    if (b != null)
                        b.onClick.AddListener(() => OnClickUpgradeStat(t, b));
                }
            }

            if (robotButton != null) robotButton.onClick.AddListener(OnClickBuyRobot);
            if (robotUpgradeButton != null) robotUpgradeButton.onClick.AddListener(OnClickUpgradeRobot);
            if (heatBeaconButton != null) heatBeaconButton.onClick.AddListener(OnClickBuyHeatBeacon);

            ApplyTabVisualState();
        }

        private void OnEnable()
        {
            SubscribeUpgradeEvents();
        }

        private void Start()
        {
            SubscribeUpgradeEvents();
            RefreshUI();
        }

        private void OnDisable()
        {
            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
                UpgradeManager.Instance.OnUpgradesChanged -= RefreshUI;
            }
        }

        private void SubscribeUpgradeEvents()
        {
            if (UpgradeManager.Instance == null)
                return;

            UpgradeManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
            UpgradeManager.Instance.OnCoinsChanged += HandleCoinsChanged;
            UpgradeManager.Instance.OnUpgradesChanged -= RefreshUI;
            UpgradeManager.Instance.OnUpgradesChanged += RefreshUI;
        }

        public void SetVisible(bool visible)
        {
            if (panelRoot != null)
                panelRoot.SetActive(visible);

            if (visible)
            {
                ApplyTabVisualState();
                RefreshUI();
            }
        }

        public void SelectTab(int tabIndex)
        {
            activeTabIndex = Mathf.Clamp(tabIndex, 0, 2);
            ApplyTabVisualState();
            RefreshUI();
        }

        private void ApplyTabVisualState()
        {
            if (contentTools != null) contentTools.SetActive(activeTabIndex == 0);
            if (contentCharacter != null) contentCharacter.SetActive(activeTabIndex == 1);
            if (contentAutomation != null) contentAutomation.SetActive(activeTabIndex == 2);

            if (tabToolsBg != null) tabToolsBg.color = activeTabIndex == 0 ? TabActiveColor : TabInactiveColor;
            if (tabCharacterBg != null) tabCharacterBg.color = activeTabIndex == 1 ? TabActiveColor : TabInactiveColor;
            if (tabAutomationBg != null) tabAutomationBg.color = activeTabIndex == 2 ? TabActiveColor : TabInactiveColor;
        }

        private void HandleCoinsChanged(int _)
        {
            if (panelRoot != null && panelRoot.activeSelf)
                RefreshUI();
        }

        private void OnClickToolRow(int index)
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.TryBuyOrEquipTool(index))
            {
                Button btn = toolRows != null && index < toolRows.Length ? toolRows[index].actionButton : null;
                PulsePurchase(btn);
            }
        }

        private void OnClickUpgradeStat(StatUpgradeType type, Button sourceButton)
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.TryUpgradeStat(type))
                PulsePurchase(sourceButton);
        }

        private void OnClickBuyRobot()
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.TryBuyRobot())
                PulsePurchase(robotButton);
        }

        private void OnClickUpgradeRobot()
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.TryUpgradeRobotSpeed())
                PulsePurchase(robotUpgradeButton);
        }

        private void OnClickBuyHeatBeacon()
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.TryBuyHeatBeacon())
                PulsePurchase(heatBeaconButton);
        }

        private void PulsePurchase(Button btn)
        {
            RefreshUI();
            if (btn != null) FeedbackManager.Instance?.PunchScale(btn.transform, 1.08f, 0.14f);
            if (currentCoinsText != null) FeedbackManager.Instance?.PunchScale(currentCoinsText.transform, 1.12f, 0.16f);
        }

        public void RefreshUI()
        {
            UpgradeManager mgr = UpgradeManager.Instance;
            if (mgr == null)
                return;

            if (currentCoinsText != null)
                currentCoinsText.text = $"Số dư hiện tại: {mgr.Coins} Xu";

            RefreshToolsTab(mgr);
            RefreshCharacterTab(mgr);
            RefreshAutomationTab(mgr);
        }

        private void RefreshToolsTab(UpgradeManager mgr)
        {
            if (toolRows == null)
                return;

            for (int i = 0; i < toolRows.Length; i++)
            {
                ToolRowWidgets row = toolRows[i];
                ToolData tool = mgr.GetTool(i);
                if (tool == null)
                    continue;

                bool unlocked = mgr.IsToolUnlocked(i);
                bool equipped = mgr.IsToolEquipped(i);

                if (row.nameText != null)
                    row.nameText.text = $"[{i + 1}] {tool.displayNameVi}";

                if (row.statsText != null)
                {
                    float effectiveRadius = tool.baseRadius * mgr.GetRadiusMultiplier();
                    string shapeHint = tool.clearingShape == "Cone" ? " • Thổi nón" : "";
                    row.statsText.text = $"Bán kính: {effectiveRadius:F2}m  •  Tốc độ: {tool.baseClearSpeed:F2}  •  Tầm với: {tool.reachDistance:F1}m{shapeHint}";
                }

                if (row.buttonLabelText != null)
                {
                    if (equipped) row.buttonLabelText.text = "Đang dùng";
                    else if (unlocked) row.buttonLabelText.text = "Trang bị";
                    else row.buttonLabelText.text = $"Mua • {tool.unlockCost} Xu";
                }

                bool canInteract = unlocked ? !equipped : mgr.Coins >= tool.unlockCost;
                if (row.actionButton != null)
                    row.actionButton.interactable = canInteract;

                if (row.buttonBgImage != null)
                {
                    if (equipped) row.buttonBgImage.color = BtnEquippedColor;
                    else if (unlocked) row.buttonBgImage.color = BtnEquipReadyColor;
                    else row.buttonBgImage.color = mgr.Coins >= tool.unlockCost ? BtnBuyReadyColor : BtnDisabledColor;
                }
            }
        }

        private void RefreshCharacterTab(UpgradeManager mgr)
        {
            if (statRows == null)
                return;

            for (int i = 0; i < statRows.Length; i++)
            {
                StatRowWidgets row = statRows[i];
                StatUpgradeSpec spec = mgr.GetSpec(row.type);
                int level = mgr.GetStatLevel(row.type);
                bool isMax = level >= spec.maxLevel;
                int cost = spec.GetCostForLevel(level);

                if (row.titleText != null)
                    row.titleText.text = $"{spec.displayNameVi}  (Lv {level} / {spec.maxLevel})";

                if (row.detailText != null)
                    row.detailText.text = BuildStatComparisonText(mgr, row.type, spec, level, isMax);

                if (row.priceText != null)
                    row.priceText.text = isMax ? "TỐI ĐA" : $"Nâng • {cost} Xu";

                if (row.levelSlider != null)
                    row.levelSlider.value = spec.maxLevel > 0 ? (float)level / spec.maxLevel : 1f;

                if (row.actionButton != null)
                    row.actionButton.interactable = !isMax && mgr.Coins >= cost;
            }
        }

        private string BuildStatComparisonText(UpgradeManager mgr, StatUpgradeType type, StatUpgradeSpec spec, int level, bool isMax)
        {
            switch (type)
            {
                case StatUpgradeType.BagCapacity:
                {
                    float cur = mgr.GetCurrentBagCapacity();
                    float next = cur + spec.bonusPerLevel;
                    return isMax ? $"Dung tích túi: {cur:F0} (Tối đa)" : $"Dung tích túi: {cur:F0} -> {next:F0}";
                }
                case StatUpgradeType.ClearingRadius:
                {
                    int curPct = Mathf.RoundToInt(level * spec.bonusPerLevel);
                    int nextPct = Mathf.RoundToInt((level + 1) * spec.bonusPerLevel);
                    return isMax ? $"Cộng thêm bán kính: +{curPct}% (Tối đa)" : $"Cộng thêm bán kính: +{curPct}% -> +{nextPct}%";
                }
                case StatUpgradeType.MoveSpeed:
                {
                    float cur = mgr.GetCurrentMoveSpeed();
                    float next = cur + spec.bonusPerLevel;
                    return isMax ? $"Tốc độ chạy: {cur:F1} m/s (Tối đa)" : $"Tốc độ chạy: {cur:F1} -> {next:F1} m/s";
                }
                case StatUpgradeType.ThermalSuit:
                {
                    float curResist = (1f - mgr.GetColdDrainMultiplier()) * 100f;
                    float factor = Mathf.Clamp(1f - spec.bonusPerLevel * 0.01f, 0.5f, 0.99f);
                    float nextResist = (1f - Mathf.Pow(factor, level + 1)) * 100f;
                    return isMax ? $"Kháng lạnh ngoài trời: {curResist:F0}% (Tối đa)" : $"Kháng lạnh ngoài trời: {curResist:F0}% -> {nextResist:F0}%";
                }
                default:
                    return string.Empty;
            }
        }

        private void RefreshAutomationTab(UpgradeManager mgr)
        {
            RobotSpawner spawner = mgr.RobotSpawner;
            if (spawner != null)
            {
                bool isMaxRobots = spawner.RobotCount >= spawner.MaxRobots;
                int robotCost = spawner.GetNextRobotCost();

                if (robotTitleText != null)
                    robotTitleText.text = $"Robot Dọn Tuyết SnowBot  ({spawner.RobotCount} / {spawner.MaxRobots})";

                if (robotDescText != null)
                    robotDescText.text = isMaxRobots
                        ? "Đã đạt số lượng Robot tối đa ngoài sân tuyết"
                        : "Tự động tìm tuyết, cày ủi & mang về đổi Xu liên tục";

                if (robotPriceText != null)
                    robotPriceText.text = isMaxRobots ? "TỐI ĐA" : $"Mua • {robotCost} Xu";

                if (robotSlider != null)
                    robotSlider.value = spawner.MaxRobots > 0 ? (float)spawner.RobotCount / spawner.MaxRobots : 1f;

                if (robotButton != null)
                    robotButton.interactable = !isMaxRobots && mgr.Coins >= robotCost;

                bool isMaxUpg = spawner.RobotSpeedLevel >= spawner.MaxSpeedLevel;
                int upgCost = spawner.GetNextSpeedCost();

                if (robotUpgradeTitleText != null)
                    robotUpgradeTitleText.text = $"Nâng cấp Robot  (Cấp {spawner.RobotSpeedLevel} / {spawner.MaxSpeedLevel})";

                if (robotUpgradeDescText != null)
                    robotUpgradeDescText.text = $"Chạy {spawner.GetCurrentRobotSpeed():F1}m/s • Rộng {spawner.GetCurrentRobotRadius():F2}m • Khoang {spawner.GetCurrentRobotCapacity():F0} • Xu x{spawner.GetCurrentCoinMultiplier():F2}";

                if (robotUpgradePriceText != null)
                    robotUpgradePriceText.text = isMaxUpg ? "TỐI ĐA" : $"Nâng • {upgCost} Xu";

                if (robotUpgradeSlider != null)
                    robotUpgradeSlider.value = spawner.MaxSpeedLevel > 0 ? (float)spawner.RobotSpeedLevel / spawner.MaxSpeedLevel : 1f;

                if (robotUpgradeButton != null)
                    robotUpgradeButton.interactable = !isMaxUpg && mgr.Coins >= upgCost;
            }

            bool isMaxBeacons = mgr.HeatBeaconsPurchased >= mgr.MaxHeatBeacons;
            int beaconCost = mgr.GetNextHeatBeaconCost();

            if (heatBeaconTitleText != null)
                heatBeaconTitleText.text = $"Cột Sưởi Di Động [F]  ({mgr.HeatBeaconsPurchased} / {mgr.MaxHeatBeacons})";

            if (heatBeaconDescText != null)
                heatBeaconDescText.text = $"Còn sẵn đặt ngoài trời: {mgr.HeatBeaconsAvailable} cột  •  Hồi thân nhiệt trong vùng 5m";

            if (heatBeaconPriceText != null)
                heatBeaconPriceText.text = isMaxBeacons ? "TỐI ĐA" : $"Mua • {beaconCost} Xu";

            if (heatBeaconSlider != null)
                heatBeaconSlider.value = mgr.MaxHeatBeacons > 0 ? (float)mgr.HeatBeaconsPurchased / mgr.MaxHeatBeacons : 1f;

            if (heatBeaconButton != null)
                heatBeaconButton.interactable = !isMaxBeacons && mgr.Coins >= beaconCost;
        }
    }
}
