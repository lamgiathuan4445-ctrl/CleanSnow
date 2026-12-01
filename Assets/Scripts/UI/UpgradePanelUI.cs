using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CleanSnow.AI;
using CleanSnow.Core;
using CleanSnow.Snow;
using CleanSnow.Upgrades;

namespace CleanSnow.UI
{
    /// <summary>
    /// Tactile Card Shop UI anchored on the right side of the screen (4 Tabs + Quick-Sell + Achievements + Comic Bubble).
    /// Tab 0: Tools (5), Tab 1: Upgrades (5), Tab 2: Automation (6), Tab 3: Achievements (7, up to 6,000,000 snowballs).
    /// </summary>
    public class UpgradePanelUI : MonoBehaviour
    {
        private struct CardViewModel
        {
            public string id;
            public string title;
            public string description;
            public Sprite icon;
            public string badge;
            public int filledPips;
            public int maxPips;
            public string buttonText;
            public ShopItemCard.ButtonVisualState buttonState;
            public Func<ShopActionResult> onAction;
        }

        [Header("Root & Layout")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private RectTransform shopFrame;
        [SerializeField] private TMP_Text currentCoinsText;
        [SerializeField] private RectTransform coinPillTransform;
        [SerializeField] private Button closeButton;

        [Header("Quick-Sell Bag Strip")]
        [SerializeField] private TMP_Text bagStatusText;
        [SerializeField] private TMP_Text bagHintText;
        [SerializeField] private Button sellAllButton;
        [SerializeField] private Image sellAllButtonBg;
        [SerializeField] private TMP_Text sellAllLabelText;

        [Header("4 Horizontal Tabs")]
        [SerializeField] private Button tabToolsButton;
        [SerializeField] private Button tabUpgradesButton;
        [SerializeField] private Button tabAutomationButton;
        [SerializeField] private Button tabAchievementsButton;
        [SerializeField] private Image tabToolsBg;
        [SerializeField] private Image tabUpgradesBg;
        [SerializeField] private Image tabAutomationBg;
        [SerializeField] private Image tabAchievementsBg;
        [SerializeField] private Sprite tabActiveSprite;
        [SerializeField] private Sprite tabInactiveSprite;
        [SerializeField] private Sprite sellReadySprite;
        [SerializeField] private Sprite sellEmptySprite;

        [Header("3-Column Card Grid")]
        [SerializeField] private ScrollRect gridScrollRect;
        [SerializeField] private ShopItemCard[] cardPool;

        [Header("Footer Description Bar")]
        [SerializeField] private Image footerIconImage;
        [SerializeField] private TMP_Text footerTitleText;
        [SerializeField] private TMP_Text footerDescText;

        [Header("Comic Speech Bubble")]
        [SerializeField] private RectTransform speechBubbleRoot;
        [SerializeField] private TMP_Text speechBubbleText;

        [Header("Stat, Automation & Achievement Icons")]
        [SerializeField] private Sprite iconDigPower;
        [SerializeField] private Sprite iconClearingRadius;
        [SerializeField] private Sprite iconBagCapacity;
        [SerializeField] private Sprite iconMoveSpeed;
        [SerializeField] private Sprite iconThermalSuit;
        [SerializeField] private Sprite iconSnowBot;
        [SerializeField] private Sprite iconRobotUpgrade;
        [SerializeField] private Sprite iconHeatBeacon;
        [SerializeField] private Sprite iconSnowTruck;
        [SerializeField] private Sprite iconComingSoon;
        [SerializeField] private Sprite iconAchievement;

        public static event Action<string> OnItemPreviewRequested;
        public static event Action<string> OnItemCrafted;

        private readonly List<CardViewModel> activeModels = new List<CardViewModel>(8);
        private int activeTabIndex;
        private string lastHoveredItemId;
        private float bubbleTimer;
        private float bubbleAnimTimer;

        private const float BubbleVisibleDuration = 2.6f;

        private static readonly Color ColorActiveTabText = new Color(0.059f, 0.090f, 0.165f, 1f);    // #0F172A on Safety Amber
        private static readonly Color ColorInactiveTabText = new Color(0.580f, 0.639f, 0.722f, 1f);  // #94A3B8 on Dark Steel
        private static readonly Color ColorAmberButtonText = new Color(0.059f, 0.090f, 0.165f, 1f);  // #0F172A
        private static readonly Color ColorMutedText = new Color(0.580f, 0.639f, 0.722f, 1f);        // #94A3B8

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(() => GameManager.Instance?.CloseUpgradePanel());
            }

            if (sellAllButton != null)
            {
                sellAllButton.onClick.RemoveAllListeners();
                sellAllButton.onClick.AddListener(OnClickSellAll);
            }

            if (tabToolsButton != null)
            {
                tabToolsButton.onClick.RemoveAllListeners();
                tabToolsButton.onClick.AddListener(() => SelectTab(0));
            }
            if (tabUpgradesButton != null)
            {
                tabUpgradesButton.onClick.RemoveAllListeners();
                tabUpgradesButton.onClick.AddListener(() => SelectTab(1));
            }
            if (tabAutomationButton != null)
            {
                tabAutomationButton.onClick.RemoveAllListeners();
                tabAutomationButton.onClick.AddListener(() => SelectTab(2));
            }
            if (tabAchievementsButton != null)
            {
                tabAchievementsButton.gameObject.SetActive(false);
            }

            if (cardPool != null)
            {
                for (int i = 0; i < cardPool.Length; i++)
                {
                    if (cardPool[i] == null) continue;
                    cardPool[i].OnHovered += HandleCardHovered;
                    cardPool[i].OnClicked += HandleCardClicked;
                }
            }

            if (speechBubbleRoot != null)
                speechBubbleRoot.gameObject.SetActive(false);

            ApplyTabVisualState();
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void Start()
        {
            SubscribeEvents();
            RefreshUI();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void Update()
        {
            if (speechBubbleRoot == null || !speechBubbleRoot.gameObject.activeSelf)
                return;

            float dt = Time.unscaledDeltaTime;
            bubbleTimer -= dt;

            if (bubbleAnimTimer > 0f)
            {
                bubbleAnimTimer = Mathf.Max(0f, bubbleAnimTimer - dt);
                float t = 1f - (bubbleAnimTimer / 0.18f);
                float scale = Mathf.LerpUnclamped(0.72f, 1.0f, 1f + Mathf.Sin(t * Mathf.PI) * 0.14f * (1f - t));
                speechBubbleRoot.localScale = new Vector3(scale, scale, 1f);
            }
            else
            {
                speechBubbleRoot.localScale = Vector3.one;
            }

            if (bubbleTimer <= 0f)
                speechBubbleRoot.gameObject.SetActive(false);
        }

        private void SubscribeEvents()
        {
            UpgradeManager mgr = UpgradeManager.Instance;
            if (mgr != null)
            {
                mgr.OnMoneyChanged -= HandleMoneyChanged;
                mgr.OnMoneyChanged += HandleMoneyChanged;
                mgr.OnUpgradesChanged -= RefreshUI;
                mgr.OnUpgradesChanged += RefreshUI;

                if (mgr.PlayerSnowContainer != null)
                {
                    mgr.PlayerSnowContainer.OnSnowChanged -= HandleSnowBagChanged;
                    mgr.PlayerSnowContainer.OnSnowChanged += HandleSnowBagChanged;
                }
            }

            if (AchievementManager.Instance != null)
            {
                AchievementManager.Instance.OnTotalSnowballsChanged -= HandleSnowballsChanged;
                AchievementManager.Instance.OnTotalSnowballsChanged += HandleSnowballsChanged;
            }
        }

        private void UnsubscribeEvents()
        {
            UpgradeManager mgr = UpgradeManager.Instance;
            if (mgr != null)
            {
                mgr.OnMoneyChanged -= HandleMoneyChanged;
                mgr.OnUpgradesChanged -= RefreshUI;

                if (mgr.PlayerSnowContainer != null)
                    mgr.PlayerSnowContainer.OnSnowChanged -= HandleSnowBagChanged;
            }

            if (AchievementManager.Instance != null)
                AchievementManager.Instance.OnTotalSnowballsChanged -= HandleSnowballsChanged;
        }

        private void HandleMoneyChanged(double _)
        {
            if (panelRoot != null && panelRoot.activeSelf)
                RefreshUI();
        }

        private void HandleSnowBagChanged(float _cur, float _max)
        {
            if (panelRoot != null && panelRoot.activeSelf)
                RefreshQuickSellStrip(UpgradeManager.Instance);
        }

        private void HandleSnowballsChanged(long _)
        {
            if (panelRoot != null && panelRoot.activeSelf && activeTabIndex == 3)
                RefreshUI();
        }

        public void SetVisible(bool visible)
        {
            if (panelRoot != null)
                panelRoot.SetActive(visible);

            HUDController hud = GetComponentInParent<HUDController>();
            if (hud != null)
                hud.SetShopOpenMode(visible);

            if (visible)
            {
                SubscribeEvents();
                if (speechBubbleRoot != null)
                    speechBubbleRoot.gameObject.SetActive(false);
                bubbleTimer = 0f;
                ApplyTabVisualState();
                RefreshUI();
                string previewId = !string.IsNullOrEmpty(lastHoveredItemId)
                    ? lastHoveredItemId
                    : (activeModels.Count > 0 ? activeModels[0].id : "tool_snow_shovel");
                OnItemPreviewRequested?.Invoke(previewId);
            }
        }

        public void SelectTab(int tabIndex)
        {
            int next = Mathf.Clamp(tabIndex, 0, 2);
            if (next != activeTabIndex)
                lastHoveredItemId = null;

            if (cardPool != null)
            {
                for (int i = 0; i < cardPool.Length; i++)
                    cardPool[i]?.ResetHoverState();
            }

            activeTabIndex = next;
            if (gridScrollRect != null)
                gridScrollRect.verticalNormalizedPosition = 1f;

            ApplyTabVisualState();
            RefreshUI();
            if (activeModels.Count > 0)
                OnItemPreviewRequested?.Invoke(activeModels[0].id);
        }

        private void ApplyTabVisualState()
        {
            SetTabVisual(tabToolsBg, tabToolsButton, activeTabIndex == 0);
            SetTabVisual(tabUpgradesBg, tabUpgradesButton, activeTabIndex == 1);
            SetTabVisual(tabAutomationBg, tabAutomationButton, activeTabIndex == 2);
        }

        private void SetTabVisual(Image bg, Button btn, bool active)
        {
            if (bg != null)
            {
                bg.sprite = active ? tabActiveSprite : tabInactiveSprite;
                bg.color = Color.white;
            }

            if (btn != null)
            {
                TMP_Text label = btn.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                    label.color = active ? ColorActiveTabText : ColorInactiveTabText;
            }
        }

        private void OnClickSellAll()
        {
            UpgradeManager mgr = UpgradeManager.Instance;
            if (mgr == null)
                return;

            double earned = mgr.SellAllPlayerSnow();
            if (earned > 0.0)
            {
                RefreshUI();
                if (coinPillTransform != null)
                    FeedbackManager.Instance?.PunchScale(coinPillTransform, 1.12f, 0.16f);
                if (sellAllButton != null)
                    FeedbackManager.Instance?.PunchScale(sellAllButton.transform, 1.07f, 0.14f);
                ShowSpeechBubble($"[HOÀN TẤT] Đã nạp & quy đổi khoang tuyết: +{UpgradeManager.FormatMoney(earned)}!");
            }
            else
            {
                ShowSpeechBubble("[HỆ THỐNG] Khoang tuyết đang trống, chưa có dữ liệu quy đổi.");
            }
        }

        public void RefreshUI()
        {
            UpgradeManager mgr = UpgradeManager.Instance;
            if (mgr == null)
                return;

            if (currentCoinsText != null)
                currentCoinsText.text = UpgradeManager.FormatMoney(mgr.Money);

            RefreshQuickSellStrip(mgr);
            BuildActiveTabModels(mgr);
            BindCards();
            RefreshFooterFallback();
        }

        private void RefreshQuickSellStrip(UpgradeManager mgr)
        {
            if (mgr == null)
                return;

            SnowContainer bag = mgr.PlayerSnowContainer;
            int curCount = bag != null ? Mathf.FloorToInt(bag.CurrentSnow + 0.001f) : 0;
            int maxCount = bag != null ? Mathf.RoundToInt(bag.MaxCapacity) : 20;
            bool hasSnow = curCount > 0;
            double estMoney = mgr.EstimateBagSellMoney();

            if (bagStatusText != null)
                bagStatusText.text = $"KHOANG CHỨA TUYẾT: {curCount:N0} / {maxCount:N0}";

            if (bagHintText != null)
                bagHintText.text = hasSnow
                    ? $"Nạp trực tiếp vào máy • Quy đổi ~{UpgradeManager.FormatMoney(estMoney)} ($0.1/cục)"
                    : "Khoang tuyết trống — Nạp tự động khi quay về Trạm";

            if (sellAllButtonBg != null)
            {
                sellAllButtonBg.sprite = hasSnow ? sellReadySprite : sellEmptySprite;
                sellAllButtonBg.color = hasSnow ? Color.white : new Color(0.82f, 0.86f, 0.92f, 0.90f);
            }

            if (sellAllLabelText != null)
            {
                sellAllLabelText.text = hasSnow ? $"NẠP & QUY ĐỔI (+{UpgradeManager.FormatMoney(estMoney)})" : "NẠP & QUY ĐỔI";
                sellAllLabelText.color = hasSnow ? ColorAmberButtonText : ColorMutedText;
            }
        }

        private void BuildActiveTabModels(UpgradeManager mgr)
        {
            activeModels.Clear();

            if (activeTabIndex == 0)
                BuildToolsModels(mgr);
            else if (activeTabIndex == 1)
                BuildCharacterUpgradeModels(mgr);
            else if (activeTabIndex == 2)
                BuildAutomationModels(mgr);
            else
                BuildAchievementModels();
        }

        private void BuildToolsModels(UpgradeManager mgr)
        {
            int count = mgr.GetToolCount();
            for (int i = 0; i < count; i++)
            {
                int index = i;
                ToolData tool = mgr.GetTool(index);
                if (tool == null) continue;

                bool unlocked = mgr.IsToolUnlocked(index);
                bool equipped = mgr.IsToolEquipped(index);
                bool prereqMet = mgr.IsToolPrereqMet(index);
                float effectiveRadius = tool.baseRadius * mgr.GetRadiusMultiplier();
                float effectivePower = tool.baseClearSpeed * mgr.GetDigPowerMultiplier();

                string desc = !string.IsNullOrEmpty(tool.descriptionVi)
                    ? $"{tool.displayNameVi}: {tool.descriptionVi}"
                    : $"{tool.displayNameVi}: Bán kính {effectiveRadius:F2}m • Lực đào {effectivePower:F2} • Tầm với {tool.reachDistance:F1}m.";

                string btnText;
                ShopItemCard.ButtonVisualState state;
                string badge = null;

                if (equipped)
                {
                    btnText = "ĐANG DÙNG";
                    state = ShopItemCard.ButtonVisualState.Equipped;
                    badge = "ĐANG DÙNG";
                }
                else if (unlocked)
                {
                    btnText = "TRANG BỊ";
                    state = ShopItemCard.ButtonVisualState.EquipReady;
                }
                else if (!prereqMet)
                {
                    btnText = "ĐÃ KHÓA";
                    state = ShopItemCard.ButtonVisualState.Locked;
                    ToolData prev = mgr.GetTool(index - 1);
                    if (prev != null)
                        desc = $"{tool.displayNameVi}: Mở khóa {prev.displayNameVi} trước để sử dụng công cụ này.";
                }
                else
                {
                    btnText = $"CHẾ TẠO — {UpgradeManager.FormatMoney(tool.unlockCost)}";
                    state = mgr.CanAfford(tool.unlockCost)
                        ? ShopItemCard.ButtonVisualState.Affordable
                        : ShopItemCard.ButtonVisualState.Unaffordable;
                }

                activeModels.Add(new CardViewModel
                {
                    id = $"tool_{tool.toolId}",
                    title = tool.displayNameVi,
                    description = desc,
                    icon = tool.icon,
                    badge = badge,
                    filledPips = unlocked ? 1 : 0,
                    maxPips = 1,
                    buttonText = btnText,
                    buttonState = state,
                    onAction = () =>
                    {
                        mgr.TryBuyOrEquipTool(index, out ShopActionResult res);
                        return res;
                    }
                });
            }
        }

        private void BuildCharacterUpgradeModels(UpgradeManager mgr)
        {
            var specs = new[]
            {
                (StatUpgradeType.DigPower, "stat_dig_power", iconDigPower),
                (StatUpgradeType.ClearingRadius, "stat_radius", iconClearingRadius),
                (StatUpgradeType.BagCapacity, "stat_bag", iconBagCapacity),
                (StatUpgradeType.MoveSpeed, "stat_speed", iconMoveSpeed),
                (StatUpgradeType.ThermalSuit, "stat_thermal", iconThermalSuit)
            };

            for (int i = 0; i < specs.Length; i++)
            {
                StatUpgradeType type = specs[i].Item1;
                string cardId = specs[i].Item2;
                Sprite icon = specs[i].Item3;

                StatUpgradeSpec spec = mgr.GetSpec(type);
                int level = mgr.GetStatLevel(type);
                bool isMax = level >= spec.maxLevel;
                int cost = spec.GetCostForLevel(level);

                string btnText = isMax ? "TỐI ĐA" : $"NÂNG CẤP — {UpgradeManager.FormatMoney(cost)}";
                ShopItemCard.ButtonVisualState state = isMax
                    ? ShopItemCard.ButtonVisualState.Maxed
                    : (mgr.CanAfford(cost) ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable);

                activeModels.Add(new CardViewModel
                {
                    id = cardId,
                    title = spec.displayNameVi,
                    description = BuildStatFooterDescription(mgr, type, spec, level, isMax),
                    icon = icon,
                    badge = null,
                    filledPips = level,
                    maxPips = spec.maxLevel,
                    buttonText = btnText,
                    buttonState = state,
                    onAction = () =>
                    {
                        mgr.TryUpgradeStat(type, out ShopActionResult res);
                        return res;
                    }
                });
            }
        }

        private string BuildStatFooterDescription(UpgradeManager mgr, StatUpgradeType type, StatUpgradeSpec spec, int level, bool isMax)
        {
            string lvTag = $"Cấp {level}/{spec.maxLevel}";
            switch (type)
            {
                case StatUpgradeType.DigPower:
                {
                    int curPct = Mathf.RoundToInt(level * spec.bonusPerLevel);
                    int nextPct = Mathf.RoundToInt((level + 1) * spec.bonusPerLevel);
                    return isMax
                        ? $"Lực & Tốc độ đào ({lvTag}): Đã đạt +{curPct}% tốc độ phá băng tuyết tối đa."
                        : $"Lực & Tốc độ đào ({lvTag}): Tăng +{curPct}% -> +{nextPct}% tốc độ cào/thổi mọi dụng cụ.";
                }
                case StatUpgradeType.ClearingRadius:
                {
                    int curPct = Mathf.RoundToInt(level * spec.bonusPerLevel);
                    int nextPct = Mathf.RoundToInt((level + 1) * spec.bonusPerLevel);
                    return isMax
                        ? $"Phạm vi phụ trợ ({lvTag}): Cộng +{curPct}% bán kính đào tối đa."
                        : $"Phạm vi phụ trợ ({lvTag}): Cộng thêm +{curPct}% -> +{nextPct}% bán kính quét.";
                }
                case StatUpgradeType.BagCapacity:
                {
                    float cur = mgr.GetCurrentBagCapacity();
                    float next = spec.GetCustomValueOrFallback(level + 1, cur);
                    return isMax
                        ? $"Sức chứa túi ({lvTag}): Mang tối đa {cur:N0} cục tuyết mỗi chuyến."
                        : $"Sức chứa túi ({lvTag}): Nâng từ {cur:N0} -> {next:N0} cục tuyết mỗi lượt ra sân.";
                }
                case StatUpgradeType.MoveSpeed:
                {
                    float cur = mgr.GetCurrentMoveSpeed();
                    float next = cur + spec.bonusPerLevel;
                    return isMax
                        ? $"Tốc độ chạy ({lvTag}): Đạt {cur:F1} m/s trên mặt băng."
                        : $"Tốc độ chạy ({lvTag}): Tăng từ {cur:F1} -> {next:F1} m/s trên Hành Tinh Băng 320m.";
                }
                case StatUpgradeType.ThermalSuit:
                {
                    float curResist = (1f - mgr.GetColdDrainMultiplier()) * 100f;
                    float factor = Mathf.Clamp(1f - spec.bonusPerLevel * 0.01f, 0.5f, 0.99f);
                    float nextResist = (1f - Mathf.Pow(factor, level + 1)) * 100f;
                    return isMax
                        ? $"Áo giữ nhiệt ({lvTag}): Giảm {curResist:F0}% tốc độ mất thân nhiệt ngoài trời."
                        : $"Áo giữ nhiệt ({lvTag}): Kháng lạnh ngoài trời {curResist:F0}% -> {nextResist:F0}%, thám hiểm xa hơn.";
                }
                default:
                    return spec.displayNameVi;
            }
        }

        private void BuildAutomationModels(UpgradeManager mgr)
        {
            RobotSpawner spawner = mgr.RobotSpawner;
            int botCount = spawner != null ? spawner.RobotCount : 0;
            int maxBots = spawner != null ? spawner.MaxRobots : 5;
            bool isMaxBots = botCount >= maxBots;
            int botCost = spawner != null ? spawner.GetNextRobotCost() : 180;

            activeModels.Add(new CardViewModel
            {
                id = "auto_snowbot",
                title = "Robot SnowBot",
                description = isMaxBots
                    ? $"Robot SnowBot ({botCount}/{maxBots}): Đã hoạt động hết công suất trên Hành Tinh Băng."
                    : $"Robot SnowBot ({botCount}/{maxBots}): Tự động đi đào tuyết, cày ủi & mang về đổi tiền liên tục.",
                icon = iconSnowBot,
                badge = null,
                filledPips = botCount,
                maxPips = maxBots,
                buttonText = isMaxBots ? "TỐI ĐA" : $"CHẾ TẠO — {UpgradeManager.FormatMoney(botCost)}",
                buttonState = isMaxBots
                    ? ShopItemCard.ButtonVisualState.Maxed
                    : (mgr.CanAfford(botCost) ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable),
                onAction = () =>
                {
                    mgr.TryBuyRobot(out ShopActionResult res);
                    return res;
                }
            });

            int upgLvl = spawner != null ? spawner.RobotSpeedLevel : 0;
            int maxUpg = spawner != null ? spawner.MaxSpeedLevel : 5;
            bool isMaxUpg = upgLvl >= maxUpg;
            int upgCost = spawner != null ? spawner.GetNextSpeedCost() : 220;
            bool hasAnyBot = botCount > 0;

            ShopItemCard.ButtonVisualState upgState;
            string upgBtnText;
            if (!hasAnyBot)
            {
                upgState = ShopItemCard.ButtonVisualState.Locked;
                upgBtnText = "ĐÃ KHÓA";
            }
            else if (isMaxUpg)
            {
                upgState = ShopItemCard.ButtonVisualState.Maxed;
                upgBtnText = "TỐI ĐA";
            }
            else
            {
                upgState = mgr.CanAfford(upgCost) ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable;
                upgBtnText = $"NÂNG CẤP — {UpgradeManager.FormatMoney(upgCost)}";
            }

            string upgDesc = !hasAnyBot
                ? "Nâng cấp Robot: Cần mua ít nhất 1 Robot SnowBot trước khi nâng cấp."
                : $"Nâng cấp Robot (Cấp {upgLvl}/{maxUpg}): Chạy {spawner.GetCurrentRobotSpeed():F1}m/s • Rộng {spawner.GetCurrentRobotRadius():F2}m • Khoang {spawner.GetCurrentRobotCapacity():F0} • Giá x{spawner.GetCurrentCoinMultiplier():F2}.";

            activeModels.Add(new CardViewModel
            {
                id = "auto_robot_upgrade",
                title = "Nâng cấp Robot",
                description = upgDesc,
                icon = iconRobotUpgrade,
                badge = null,
                filledPips = upgLvl,
                maxPips = maxUpg,
                buttonText = upgBtnText,
                buttonState = upgState,
                onAction = () =>
                {
                    mgr.TryUpgradeRobotSpeed(out ShopActionResult res);
                    return res;
                }
            });

            int beaconsOwned = mgr.HeatBeaconsPurchased;
            int maxBeacons = mgr.MaxHeatBeacons;
            bool isMaxBeacons = beaconsOwned >= maxBeacons;
            int beaconCost = mgr.GetNextHeatBeaconCost();

            activeModels.Add(new CardViewModel
            {
                id = "auto_heatbeacon",
                title = "Cột sưởi [F]",
                description = isMaxBeacons
                    ? $"Cột sưởi di động ({beaconsOwned}/{maxBeacons}): Còn sẵn {mgr.HeatBeaconsAvailable} cột. Bấm [F] đặt ngoài trời."
                    : $"Cột sưởi di động ({beaconsOwned}/{maxBeacons}): Bấm [F] đặt ngoài trời, hồi thân nhiệt +26%/s trong vùng 5m.",
                icon = iconHeatBeacon,
                badge = null,
                filledPips = beaconsOwned,
                maxPips = maxBeacons,
                buttonText = isMaxBeacons ? "TỐI ĐA" : $"CHẾ TẠO — {UpgradeManager.FormatMoney(beaconCost)}",
                buttonState = isMaxBeacons
                    ? ShopItemCard.ButtonVisualState.Maxed
                    : (mgr.CanAfford(beaconCost) ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable),
                onAction = () =>
                {
                    mgr.TryBuyHeatBeacon(out ShopActionResult res);
                    return res;
                }
            });

            activeModels.Add(new CardViewModel
            {
                id = "auto_compressor_soon",
                title = "Máy Nén Tuyết",
                description = "Máy Nén Tuyết (Sắp ra mắt): Ép khối băng giúp tăng x1.5 giá trị bán mỗi cục tuyết.",
                icon = iconComingSoon,
                badge = null,
                filledPips = 0,
                maxPips = 0,
                buttonText = "ĐÃ KHÓA",
                buttonState = ShopItemCard.ButtonVisualState.Locked,
                onAction = () => ShopActionResult.ComingSoon
            });

            activeModels.Add(new CardViewModel
            {
                id = "auto_drone_soon",
                title = "Drone Băng Giá",
                description = "Drone Băng Giá (Sắp ra mắt): Bay tuần tra quét tinh thể băng hiếm trên các đỉnh núi.",
                icon = iconComingSoon,
                badge = null,
                filledPips = 0,
                maxPips = 0,
                buttonText = "ĐÃ KHÓA",
                buttonState = ShopItemCard.ButtonVisualState.Locked,
                onAction = () => ShopActionResult.ComingSoon
            });

            activeModels.Add(new CardViewModel
            {
                id = "auto_reactor_soon",
                title = "Lò Sưởi Trung Tâm",
                description = "Lò Sưởi Trung Tâm (Sắp ra mắt): Tỏa hơi ấm bán kính rộng ra khắp khu sân trước Trạm.",
                icon = iconComingSoon,
                badge = null,
                filledPips = 0,
                maxPips = 0,
                buttonText = "ĐÃ KHÓA",
                buttonState = ShopItemCard.ButtonVisualState.Locked,
                onAction = () => ShopActionResult.ComingSoon
            });
        }

        private void BuildAchievementModels()
        {
            AchievementManager am = AchievementManager.Instance;
            if (am == null)
                return;

            long dug = am.TotalSnowballsDug;
            int count = am.MilestoneCount;
            for (int i = 0; i < count; i++)
            {
                AchievementManager.MilestoneSpec m = am.GetMilestone(i);
                bool unlocked = am.IsUnlocked(i);
                string btnText = unlocked ? "ĐÃ ĐẠT" : $"+{UpgradeManager.FormatMoney(m.rewardMoney)}";
                string progText = unlocked
                    ? $"Đã hoàn thành! Thưởng +{UpgradeManager.FormatMoney(m.rewardMoney)}"
                    : $"Tiến độ: {dug:N0} / {m.targetSnowballs:N0} cục • Thưởng +{UpgradeManager.FormatMoney(m.rewardMoney)}";

                activeModels.Add(new CardViewModel
                {
                    id = $"ach_{m.id}",
                    title = m.titleVi,
                    description = $"{m.descriptionVi} ({progText})",
                    icon = iconAchievement != null ? iconAchievement : iconDigPower,
                    badge = unlocked ? "ĐÃ ĐẠT" : null,
                    filledPips = unlocked ? 1 : 0,
                    maxPips = 1,
                    buttonText = btnText,
                    buttonState = unlocked ? ShopItemCard.ButtonVisualState.Equipped : ShopItemCard.ButtonVisualState.Maxed,
                    onAction = () => ShopActionResult.Equipped
                });
            }
        }

        private void BindCards()
        {
            if (cardPool == null)
                return;

            for (int i = 0; i < cardPool.Length; i++)
            {
                ShopItemCard card = cardPool[i];
                if (card == null) continue;

                if (i < activeModels.Count)
                {
                    card.gameObject.SetActive(true);
                    CardViewModel vm = activeModels[i];
                    card.Configure(
                        vm.id,
                        vm.title,
                        vm.description,
                        vm.icon,
                        vm.badge,
                        vm.filledPips,
                        vm.maxPips,
                        vm.buttonText,
                        vm.buttonState);
                }
                else
                {
                    card.gameObject.SetActive(false);
                }
            }
        }

        private void RefreshFooterFallback()
        {
            if (activeModels.Count == 0)
                return;

            CardViewModel chosen = activeModels[0];
            if (!string.IsNullOrEmpty(lastHoveredItemId))
            {
                for (int i = 0; i < activeModels.Count; i++)
                {
                    if (activeModels[i].id == lastHoveredItemId)
                    {
                        chosen = activeModels[i];
                        break;
                    }
                }
            }

            ApplyFooter(chosen.title, chosen.description, chosen.icon);
        }

        private void HandleCardHovered(ShopItemCard card)
        {
            if (card == null)
                return;

            lastHoveredItemId = card.ItemId;
            ApplyFooter(card.HoverTitle, card.HoverDescription, card.HoverIcon);
            OnItemPreviewRequested?.Invoke(card.ItemId);
        }

        private void HandleCardClicked(ShopItemCard card)
        {
            if (card == null)
                return;

            lastHoveredItemId = card.ItemId;
            int modelIndex = -1;
            for (int i = 0; i < activeModels.Count; i++)
            {
                if (activeModels[i].id == card.ItemId)
                {
                    modelIndex = i;
                    break;
                }
            }

            if (modelIndex < 0)
                return;

            CardViewModel vm = activeModels[modelIndex];
            ShopActionResult result = vm.onAction != null ? vm.onAction.Invoke() : ShopActionResult.Unavailable;

            switch (result)
            {
                case ShopActionResult.Success:
                    RefreshUI();
                    card.PlayPurchasePunch();
                    if (coinPillTransform != null)
                        FeedbackManager.Instance?.PunchScale(coinPillTransform, 1.12f, 0.16f);
                    OnItemCrafted?.Invoke(vm.id);
                    ShowSpeechBubble($"[HOÀN TẤT] Đã in thành công: {vm.title}!");
                    break;

                case ShopActionResult.Equipped:
                    RefreshUI();
                    card.PlayPurchasePunch();
                    OnItemCrafted?.Invoke(vm.id);
                    ShowSpeechBubble($"[HOÀN TẤT] Đã nạp & trang bị: {vm.title}.");
                    break;

                case ShopActionResult.InsufficientCoins:
                    card.PlayRejectShake();
                    ShowSpeechBubble("[HỆ THỐNG] Tín dụng không đủ để chế tạo.");
                    break;

                case ShopActionResult.LockedPrerequisite:
                    card.PlayRejectShake();
                    ShowSpeechBubble("[HỆ THỐNG] Yêu cầu chế tạo bản thiết kế bậc trước.");
                    break;

                case ShopActionResult.ComingSoon:
                    card.PlayRejectShake();
                    ShowSpeechBubble("[HỆ THỐNG] Mô-đun này đang bảo trì nâng cấp.");
                    break;

                case ShopActionResult.MaxLevel:
                    card.PlayRejectShake();
                    ShowSpeechBubble("[HỆ THỐNG] Mô-đun đã đạt công suất tối đa.");
                    break;
            }
        }

        private void ApplyFooter(string title, string description, Sprite icon)
        {
            if (footerTitleText != null)
                footerTitleText.text = string.IsNullOrEmpty(title) ? "TRẠM IN 3D & CẤP PHÁT" : title;

            if (footerDescText != null)
                footerDescText.text = string.IsNullOrEmpty(description)
                    ? "Rê chuột vào một thẻ bên trên để xem chi tiết thông số nâng cấp."
                    : description;

            if (footerIconImage != null)
            {
                footerIconImage.sprite = icon;
                footerIconImage.enabled = icon != null;
            }
        }

        private void ShowSpeechBubble(string message)
        {
            if (speechBubbleRoot == null || speechBubbleText == null)
                return;

            speechBubbleText.text = message;
            speechBubbleRoot.gameObject.SetActive(true);
            speechBubbleRoot.localScale = Vector3.one * 0.78f;
            bubbleTimer = BubbleVisibleDuration;
            bubbleAnimTimer = 0.18f;
        }
    }
}
