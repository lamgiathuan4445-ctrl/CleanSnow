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
    /// Tactile Card Shop UI anchored on the right side of the screen (5 stacked sections + comic speech bubble).
    /// Tab 0: Digging Tools (5), Tab 1: Character Upgrades (5), Tab 2: Automation & Station Gear (6).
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
            public bool canAutoRecommend;
            public int recommendCost;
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

        [Header("Tabs")]
        [SerializeField] private Button tabToolsButton;
        [SerializeField] private Button tabUpgradesButton;
        [SerializeField] private Button tabAutomationButton;
        [SerializeField] private Image tabToolsBg;
        [SerializeField] private Image tabUpgradesBg;
        [SerializeField] private Image tabAutomationBg;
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

        [Header("Stat & Automation Icons")]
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

        private readonly List<CardViewModel> activeModels = new List<CardViewModel>(8);
        private int activeTabIndex;
        private string lastHoveredItemId;
        private float bubbleTimer;
        private float bubbleAnimTimer;
        private int funnyLineIndex;

        private const float BubbleVisibleDuration = 2.0f;

        private static readonly Color ColorNavy = new Color(0.106f, 0.231f, 0.435f, 1f);
        private static readonly Color ColorMutedText = new Color(0.35f, 0.43f, 0.54f, 1f);

        private static readonly string[] PoorFunnyLines =
        {
            "Chưa đủ tiền rồi, ra xúc thêm tuyết nhé!",
            "Ví đang mỏng lắm, ghé lò tan tuyết kiếm thêm Xu nào!",
            "Còn thiếu một chút Xu nữa thôi, cố lên!"
        };

        private static readonly string[] LockedFunnyLines =
        {
            "Cần mở khóa món cấp trước đã!",
            "Hãy sở hữu trang bị bậc trước để mở món này!",
            "Chưa đủ điều kiện mở khóa rồi!"
        };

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
            if (mgr == null)
                return;

            mgr.OnCoinsChanged -= HandleCoinsOrBagChanged;
            mgr.OnCoinsChanged += HandleCoinsOrBagChanged;
            mgr.OnUpgradesChanged -= RefreshUI;
            mgr.OnUpgradesChanged += RefreshUI;

            if (mgr.PlayerSnowContainer != null)
            {
                mgr.PlayerSnowContainer.OnSnowChanged -= HandleSnowBagChanged;
                mgr.PlayerSnowContainer.OnSnowChanged += HandleSnowBagChanged;
            }
        }

        private void UnsubscribeEvents()
        {
            UpgradeManager mgr = UpgradeManager.Instance;
            if (mgr == null)
                return;

            mgr.OnCoinsChanged -= HandleCoinsOrBagChanged;
            mgr.OnUpgradesChanged -= RefreshUI;

            if (mgr.PlayerSnowContainer != null)
                mgr.PlayerSnowContainer.OnSnowChanged -= HandleSnowBagChanged;
        }

        private void HandleCoinsOrBagChanged(int _)
        {
            if (panelRoot != null && panelRoot.activeSelf)
                RefreshUI();
        }

        private void HandleSnowBagChanged(float _cur, float _max)
        {
            if (panelRoot != null && panelRoot.activeSelf)
                RefreshQuickSellStrip(UpgradeManager.Instance);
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
                    label.color = ColorNavy;
            }
        }

        private void OnClickSellAll()
        {
            UpgradeManager mgr = UpgradeManager.Instance;
            if (mgr == null)
                return;

            int earned = mgr.SellAllPlayerSnow();
            if (earned > 0)
            {
                RefreshUI();
                if (coinPillTransform != null)
                    FeedbackManager.Instance?.PunchScale(coinPillTransform, 1.12f, 0.16f);
                if (sellAllButton != null)
                    FeedbackManager.Instance?.PunchScale(sellAllButton.transform, 1.07f, 0.14f);
                ShowSpeechBubble($"Tuyệt vời! Đã bán sạch túi tuyết nhận +{earned:N0}$!");
            }
            else
            {
                ShowSpeechBubble("Túi đang trống, hãy ra ngoài xúc thêm tuyết nhé!");
            }
        }

        public void RefreshUI()
        {
            UpgradeManager mgr = UpgradeManager.Instance;
            if (mgr == null)
                return;

            if (currentCoinsText != null)
                currentCoinsText.text = $"${mgr.Coins:N0}";

            RefreshQuickSellStrip(mgr);
            BuildActiveTabModels(mgr);
            AssignRecommendedBadge();
            BindCards();
            RefreshFooterFallback();
        }

        private void RefreshQuickSellStrip(UpgradeManager mgr)
        {
            if (mgr == null)
                return;

            SnowContainer bag = mgr.PlayerSnowContainer;
            float cur = bag != null ? bag.CurrentSnow : 0f;
            float max = bag != null ? bag.MaxCapacity : 28f;
            bool hasSnow = cur > 0.05f;
            int estCoins = mgr.EstimateBagSellCoins();

            if (bagStatusText != null)
                bagStatusText.text = $"TÚI TUYẾT: {Mathf.FloorToInt(cur)} / {Mathf.RoundToInt(max)}";

            if (bagHintText != null)
                bagHintText.text = hasSnow
                    ? $"Quy đổi thành ~${estCoins:N0} ngay tại trạm để nâng cấp"
                    : "Túi đang trống — Ra ngoài xúc tuyết để kiếm Xu!";

            if (sellAllButtonBg != null)
            {
                sellAllButtonBg.sprite = hasSnow ? sellReadySprite : sellEmptySprite;
                sellAllButtonBg.color = hasSnow ? Color.white : new Color(0.86f, 0.89f, 0.93f, 0.88f);
            }

            if (sellAllLabelText != null)
            {
                sellAllLabelText.text = hasSnow ? $"BÁN TẤT CẢ (+${estCoins:N0})" : "BÁN TẤT CẢ";
                sellAllLabelText.color = hasSnow ? ColorNavy : ColorMutedText;
            }
        }

        private void BuildActiveTabModels(UpgradeManager mgr)
        {
            activeModels.Clear();

            if (activeTabIndex == 0)
                BuildToolsModels(mgr);
            else if (activeTabIndex == 1)
                BuildCharacterUpgradeModels(mgr);
            else
                BuildAutomationModels(mgr);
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
                    btnText = $"${tool.unlockCost:N0}";
                    state = mgr.Coins >= tool.unlockCost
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
                    canAutoRecommend = !unlocked && prereqMet,
                    recommendCost = tool.unlockCost,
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

                string btnText = isMax ? "TỐI ĐA" : $"${cost:N0}";
                ShopItemCard.ButtonVisualState state = isMax
                    ? ShopItemCard.ButtonVisualState.Maxed
                    : (mgr.Coins >= cost ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable);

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
                    canAutoRecommend = !isMax,
                    recommendCost = cost,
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
                        ? $"Lực & Tốc độ đào ({lvTag}): Đã đạt +{curPct}% tốc độ phá tuyết tối đa."
                        : $"Lực & Tốc độ đào ({lvTag}): Tăng +{curPct}% -> +{nextPct}% tốc độ cào/thổi mọi dụng cụ.";
                }
                case StatUpgradeType.ClearingRadius:
                {
                    int curPct = Mathf.RoundToInt(level * spec.bonusPerLevel);
                    int nextPct = Mathf.RoundToInt((level + 1) * spec.bonusPerLevel);
                    return isMax
                        ? $"Phạm vi phụ trợ ({lvTag}): Cộng +{curPct}% bán kính đào tối đa."
                        : $"Phạm vi phụ trợ ({lvTag}): Cộng thêm +{curPct}% -> +{nextPct}% bán kính quét cho mọi dụng cụ.";
                }
                case StatUpgradeType.BagCapacity:
                {
                    float cur = mgr.GetCurrentBagCapacity();
                    float next = cur + spec.bonusPerLevel;
                    return isMax
                        ? $"Sức chứa túi ({lvTag}): Mang tối đa {cur:F0} tuyết mỗi chuyến."
                        : $"Sức chứa túi ({lvTag}): Nâng từ {cur:F0} -> {next:F0} đơn vị tuyết mỗi lượt ra sân.";
                }
                case StatUpgradeType.MoveSpeed:
                {
                    float cur = mgr.GetCurrentMoveSpeed();
                    float next = cur + spec.bonusPerLevel;
                    return isMax
                        ? $"Tốc độ chạy ({lvTag}): Đạt {cur:F1} m/s trên mặt tuyết."
                        : $"Tốc độ chạy ({lvTag}): Tăng từ {cur:F1} -> {next:F1} m/s để di chuyển nhanh ngoài trời.";
                }
                case StatUpgradeType.ThermalSuit:
                {
                    float curResist = (1f - mgr.GetColdDrainMultiplier()) * 100f;
                    float factor = Mathf.Clamp(1f - spec.bonusPerLevel * 0.01f, 0.5f, 0.99f);
                    float nextResist = (1f - Mathf.Pow(factor, level + 1)) * 100f;
                    return isMax
                        ? $"Áo giữ nhiệt ({lvTag}): Giảm {curResist:F0}% tốc độ mất thân nhiệt ngoài trời."
                        : $"Áo giữ nhiệt ({lvTag}): Kháng lạnh ngoài trời {curResist:F0}% -> {nextResist:F0}%, ở ngoài lâu hơn.";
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
            int botCost = spawner != null ? spawner.GetNextRobotCost() : 300;

            activeModels.Add(new CardViewModel
            {
                id = "auto_snowbot",
                title = "Robot SnowBot",
                description = isMaxBots
                    ? $"Robot SnowBot ({botCount}/{maxBots}): Đã hoạt động hết công suất ngoài sân tuyết."
                    : $"Robot SnowBot ({botCount}/{maxBots}): Tự động chạy tìm tuyết, ủi sạch & mang về đổi Xu.",
                icon = iconSnowBot,
                badge = null,
                filledPips = botCount,
                maxPips = maxBots,
                buttonText = isMaxBots ? "TỐI ĐA" : $"${botCost:N0}",
                buttonState = isMaxBots
                    ? ShopItemCard.ButtonVisualState.Maxed
                    : (mgr.Coins >= botCost ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable),
                canAutoRecommend = !isMaxBots,
                recommendCost = botCost,
                onAction = () =>
                {
                    mgr.TryBuyRobot(out ShopActionResult res);
                    return res;
                }
            });

            int upgLvl = spawner != null ? spawner.RobotSpeedLevel : 0;
            int maxUpg = spawner != null ? spawner.MaxSpeedLevel : 5;
            bool isMaxUpg = upgLvl >= maxUpg;
            int upgCost = spawner != null ? spawner.GetNextSpeedCost() : 250;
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
                upgState = mgr.Coins >= upgCost ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable;
                upgBtnText = $"${upgCost:N0}";
            }

            string upgDesc = !hasAnyBot
                ? "Nâng cấp Robot: Cần mua ít nhất 1 Robot SnowBot trước khi nâng cấp."
                : $"Nâng cấp Robot (Cấp {upgLvl}/{maxUpg}): Chạy {spawner.GetCurrentRobotSpeed():F1}m/s • Rộng {spawner.GetCurrentRobotRadius():F2}m • Khoang {spawner.GetCurrentRobotCapacity():F0} • Xu x{spawner.GetCurrentCoinMultiplier():F2}.";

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
                canAutoRecommend = hasAnyBot && !isMaxUpg,
                recommendCost = upgCost,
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
                buttonText = isMaxBeacons ? "TỐI ĐA" : $"${beaconCost:N0}",
                buttonState = isMaxBeacons
                    ? ShopItemCard.ButtonVisualState.Maxed
                    : (mgr.Coins >= beaconCost ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable),
                canAutoRecommend = !isMaxBeacons,
                recommendCost = beaconCost,
                onAction = () =>
                {
                    mgr.TryBuyHeatBeacon(out ShopActionResult res);
                    return res;
                }
            });

            bool truckUnlocked = mgr.IsTruckUnlocked;
            int truckCost = mgr.TruckUnlockCost;
            activeModels.Add(new CardViewModel
            {
                id = "auto_snow_truck",
                title = "Xe Ủi Tuyết",
                description = truckUnlocked
                    ? "Xe Ủi Tuyết (Đã mở): Lên xe bấm [E] trước cửa nhà kho để cày san phẳng những đồi tuyết lớn!"
                    : "Xe Ủi Tuyết: Mở khóa xe ủi hạng nặng giúp đẩy sạch diện tích tuyết rộng cực nhanh.",
                icon = iconSnowTruck,
                badge = truckUnlocked ? "ĐÃ MỞ" : null,
                filledPips = truckUnlocked ? 1 : 0,
                maxPips = 1,
                buttonText = truckUnlocked ? "ĐÃ MỞ" : $"${truckCost:N0}",
                buttonState = truckUnlocked
                    ? ShopItemCard.ButtonVisualState.Equipped
                    : (mgr.Coins >= truckCost ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable),
                canAutoRecommend = !truckUnlocked,
                recommendCost = truckCost,
                onAction = () =>
                {
                    mgr.TryUnlockTruck(out ShopActionResult res);
                    return res;
                }
            });

            activeModels.Add(new CardViewModel
            {
                id = "auto_drone_soon",
                title = "Drone Dò Kho Báu",
                description = "Drone Dò Kho Báu (Sắp ra mắt): Tự động bay quét tinh thể băng ẩn và thưởng thêm Xu.",
                icon = iconComingSoon,
                badge = null,
                filledPips = 0,
                maxPips = 0,
                buttonText = "ĐÃ KHÓA",
                buttonState = ShopItemCard.ButtonVisualState.Locked,
                canAutoRecommend = false,
                recommendCost = int.MaxValue,
                onAction = () => ShopActionResult.ComingSoon
            });

            activeModels.Add(new CardViewModel
            {
                id = "auto_reactor_soon",
                title = "Lò Sưởi Trung Tâm",
                description = "Lò Sưởi Trung Tâm (Sắp ra mắt): Mở rộng vùng ấm toàn khu sân trước của Trạm Bắc Cực.",
                icon = iconComingSoon,
                badge = null,
                filledPips = 0,
                maxPips = 0,
                buttonText = "ĐÃ KHÓA",
                buttonState = ShopItemCard.ButtonVisualState.Locked,
                canAutoRecommend = false,
                recommendCost = int.MaxValue,
                onAction = () => ShopActionResult.ComingSoon
            });
        }

        private void AssignRecommendedBadge()
        {
            UpgradeManager mgr = UpgradeManager.Instance;
            if (mgr == null)
                return;

            int bestIndex = -1;
            int bestCost = int.MaxValue;
            for (int i = 0; i < activeModels.Count; i++)
            {
                CardViewModel vm = activeModels[i];
                if (!vm.canAutoRecommend || mgr.Coins < vm.recommendCost)
                    continue;
                if (vm.recommendCost < bestCost)
                {
                    bestCost = vm.recommendCost;
                    bestIndex = i;
                }
            }

            if (bestIndex >= 0 && string.IsNullOrEmpty(activeModels[bestIndex].badge))
            {
                CardViewModel best = activeModels[bestIndex];
                best.badge = "ĐỀ XUẤT";
                activeModels[bestIndex] = best;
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
                    break;

                case ShopActionResult.Equipped:
                    RefreshUI();
                    card.PlayPurchasePunch();
                    break;

                case ShopActionResult.InsufficientCoins:
                    card.PlayRejectShake();
                    ShowSpeechBubble(PoorFunnyLines[funnyLineIndex++ % PoorFunnyLines.Length]);
                    break;

                case ShopActionResult.LockedPrerequisite:
                    card.PlayRejectShake();
                    ShowSpeechBubble(LockedFunnyLines[funnyLineIndex++ % LockedFunnyLines.Length]);
                    break;

                case ShopActionResult.ComingSoon:
                    card.PlayRejectShake();
                    ShowSpeechBubble("Trang bị này sắp ra mắt tại Trạm Bắc Cực!");
                    break;

                case ShopActionResult.MaxLevel:
                    card.PlayRejectShake();
                    ShowSpeechBubble("Món này đã đạt cấp tối đa rồi!");
                    break;
            }
        }

        private void ApplyFooter(string title, string description, Sprite icon)
        {
            if (footerTitleText != null)
                footerTitleText.text = string.IsNullOrEmpty(title) ? "TRẠM NÂNG CẤP" : title;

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
