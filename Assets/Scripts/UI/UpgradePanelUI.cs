using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using CleanSnow.AI;
using CleanSnow.Core;
using CleanSnow.Snow;
using CleanSnow.Upgrades;

namespace CleanSnow.UI
{
    /// <summary>
    /// Layer 2 — Tactile Field-Manual Menu (Retro-Industrial Arctic Stylized):
    /// Warm cream manual sheet (#F5F0E1) with thick 3px dark-slate ink border (#1E293B),
    /// hard offset shadow, 4 pastel folder tabs along top edge, dashed-line list rows,
    /// tilted (-1.6 deg) detail note card with orange rescue tape & coffee ring stain,
    /// and full keyboard/mouse navigation + FabricatorTerminal 3D preview sync.
    /// </summary>
    public class UpgradePanelUI : MonoBehaviour
    {
        private struct CardViewModel
        {
            public string id;
            public string categoryVi;
            public string title;
            public string description;
            public Sprite icon;
            public string shortPriceStatus;
            public string levelLabel;
            public string currentLabel;
            public string nextLabel;
            public string priceLabel;
            public string statusHint;
            public bool isErrorHint;
            public string buttonText;
            public ShopItemCard.ButtonVisualState buttonState;
            public Func<ShopActionResult> onAction;
        }

        [Header("Root & Layout")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private RectTransform shopFrame;
        [SerializeField] private TMP_Text sheetTitleText;
        [SerializeField] private TMP_Text sheetCountText;
        [SerializeField] private TMP_Text currentCoinsText;
        [SerializeField] private RectTransform coinPillTransform;
        [SerializeField] private Button closeButton;

        [Header("Quick-Sell Bag Strip")]
        [SerializeField] private TMP_Text bagStatusText;
        [SerializeField] private TMP_Text bagHintText;
        [SerializeField] private Button sellAllButton;
        [SerializeField] private Image sellAllButtonBg;
        [SerializeField] private TMP_Text sellAllLabelText;
        [SerializeField] private Sprite sellReadySprite;
        [SerializeField] private Sprite sellEmptySprite;

        [Header("4 Pastel Folder Tabs")]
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

        [Header("Left Sheet Dashed List (FieldManualRow 0..6)")]
        [SerializeField] private ScrollRect gridScrollRect;
        [SerializeField] private FieldManualRow[] manualRows;

        [Header("Right Tilted Detail Note Card")]
        [SerializeField] private RectTransform detailCardRoot;
        [SerializeField] private Image detailIconImage;
        [SerializeField] private TMP_Text detailCategoryText;
        [SerializeField] private TMP_Text detailTitleText;
        [SerializeField] private TMP_Text detailDescText;
        [SerializeField] private TMP_Text detailLevelValueText;
        [SerializeField] private TMP_Text detailCurrentValueText;
        [SerializeField] private TMP_Text detailNextValueText;
        [SerializeField] private TMP_Text detailPriceValueText;
        [SerializeField] private Button detailActionButton;
        [SerializeField] private Image detailActionButtonBg;
        [SerializeField] private TMP_Text detailActionButtonText;
        [SerializeField] private TMP_Text detailStatusHintText;
        [SerializeField] private Sprite ctaGoldSprite;
        [SerializeField] private Sprite ctaCyanSprite;
        [SerializeField] private Sprite ctaEquippedSprite;
        [SerializeField] private Sprite ctaLockedSprite;

        [Header("Status Toast")]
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
        private int selectedIndex;
        private float bubbleTimer;
        private float bubbleAnimTimer;

        private const float BubbleVisibleDuration = 2.4f;

        private static readonly Color[] TabPastelColors =
        {
            new Color(0.655f, 0.843f, 0.773f, 1f), // #A7D7C5 Mint (Dụng cụ)
            new Color(0.965f, 0.863f, 0.518f, 1f), // #F6DC84 Pastel Yellow (Nâng cấp)
            new Color(0.929f, 0.890f, 0.800f, 1f), // #EDE3CC Warm Cream (Robot & Trạm)
            new Color(0.957f, 0.647f, 0.541f, 1f), // #F4A58A Coral (Thành tựu)
        };

        private static readonly Color ColorInkDark = new Color(0.118f, 0.161f, 0.231f, 1f);     // #1E293B
        private static readonly Color ColorInkMuted = new Color(0.392f, 0.455f, 0.545f, 1f);    // #64748B
        private static readonly Color ColorErrorCoral = new Color(0.863f, 0.149f, 0.149f, 1f);  // #DC2626
        private static readonly Color ColorCyanHint = new Color(0.024f, 0.545f, 0.655f, 1f);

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

            if (detailActionButton != null)
            {
                detailActionButton.onClick.RemoveAllListeners();
                detailActionButton.onClick.AddListener(ExecuteSelectedItemAction);
            }

            BindTabButton(tabToolsButton, 0);
            BindTabButton(tabUpgradesButton, 1);
            BindTabButton(tabAutomationButton, 2);
            BindTabButton(tabAchievementsButton, 3);

            if (manualRows != null)
            {
                for (int i = 0; i < manualRows.Length; i++)
                {
                    if (manualRows[i] == null) continue;
                    manualRows[i].OnHovered += HandleRowHovered;
                    manualRows[i].OnClicked += HandleRowClicked;
                }
            }

            if (speechBubbleRoot != null)
                speechBubbleRoot.gameObject.SetActive(false);

            ApplyTabVisualState();
        }

        private void BindTabButton(Button btn, int index)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => SelectTab(index));
        }

        private void OnEnable() => SubscribeEvents();
        private void Start()
        {
            SubscribeEvents();
            RefreshUI();
        }
        private void OnDisable() => UnsubscribeEvents();

        private void Update()
        {
            if (panelRoot != null && panelRoot.activeSelf)
                HandleKeyboardNavigation();

            if (speechBubbleRoot == null || !speechBubbleRoot.gameObject.activeSelf)
                return;

            float dt = Time.unscaledDeltaTime;
            bubbleTimer -= dt;

            if (bubbleAnimTimer > 0f)
            {
                bubbleAnimTimer = Mathf.Max(0f, bubbleAnimTimer - dt);
                float t = 1f - (bubbleAnimTimer / 0.18f);
                float scale = Mathf.LerpUnclamped(0.75f, 1.0f, 1f + Mathf.Sin(t * Mathf.PI) * 0.12f * (1f - t));
                speechBubbleRoot.localScale = new Vector3(scale, scale, 1f);
            }
            else
            {
                speechBubbleRoot.localScale = Vector3.one;
            }

            if (bubbleTimer <= 0f)
                speechBubbleRoot.gameObject.SetActive(false);
        }

        private void HandleKeyboardNavigation()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                SelectRow(selectedIndex - 1);
            else if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)
                SelectRow(selectedIndex + 1);
            else if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                SelectTab((activeTabIndex + 3) % 4);
            else if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                SelectTab((activeTabIndex + 1) % 4);
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                ExecuteSelectedItemAction();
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
                string previewId = (selectedIndex >= 0 && selectedIndex < activeModels.Count)
                    ? activeModels[selectedIndex].id
                    : "tool_snow_shovel";
                OnItemPreviewRequested?.Invoke(previewId);
            }
        }

        public void SelectTab(int tabIndex)
        {
            int next = Mathf.Clamp(tabIndex, 0, 3);
            if (next != activeTabIndex)
                selectedIndex = 0;

            activeTabIndex = next;
            if (gridScrollRect != null)
                gridScrollRect.verticalNormalizedPosition = 1f;

            ApplyTabVisualState();
            RefreshUI();
            if (activeModels.Count > 0)
                OnItemPreviewRequested?.Invoke(activeModels[Mathf.Clamp(selectedIndex, 0, activeModels.Count - 1)].id);
        }

        public void SelectRow(int index)
        {
            if (activeModels.Count == 0)
                return;

            selectedIndex = ((index % activeModels.Count) + activeModels.Count) % activeModels.Count;
            UpdateRowSelectionVisuals();
            ApplyDetailCard(activeModels[selectedIndex]);
            OnItemPreviewRequested?.Invoke(activeModels[selectedIndex].id);
        }

        private void ApplyTabVisualState()
        {
            SetTabVisual(tabToolsBg, tabToolsButton, 0, activeTabIndex == 0);
            SetTabVisual(tabUpgradesBg, tabUpgradesButton, 1, activeTabIndex == 1);
            SetTabVisual(tabAutomationBg, tabAutomationButton, 2, activeTabIndex == 2);
            SetTabVisual(tabAchievementsBg, tabAchievementsButton, 3, activeTabIndex == 3);
        }

        private void SetTabVisual(Image bg, Button btn, int idx, bool active)
        {
            Color pastel = TabPastelColors[Mathf.Clamp(idx, 0, TabPastelColors.Length - 1)];
            if (bg != null)
            {
                bg.sprite = active ? tabActiveSprite : tabInactiveSprite;
                bg.color = active ? pastel : Color.Lerp(pastel, new Color(0.84f, 0.80f, 0.72f, 1f), 0.45f);
                Vector2 p = bg.rectTransform.anchoredPosition;
                bg.rectTransform.anchoredPosition = new Vector2(p.x, active ? 4f : 0f);
            }

            if (btn != null)
            {
                TMP_Text label = btn.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                    label.color = active ? ColorInkDark : ColorInkMuted;
            }
        }

        private void OnClickSellAll()
        {
            UpgradeManager mgr = UpgradeManager.Instance;
            if (mgr == null) return;

            double earned = mgr.SellAllPlayerSnow();
            if (earned > 0.0)
            {
                RefreshUI();
                if (coinPillTransform != null)
                    FeedbackManager.Instance?.PunchScale(coinPillTransform, 1.12f, 0.16f);
                if (sellAllButton != null)
                    FeedbackManager.Instance?.PunchScale(sellAllButton.transform, 1.07f, 0.14f);
                ShowSpeechBubble($"[HOÀN TẤT] Đã quy đổi khoang tuyết: +{UpgradeManager.FormatMoney(earned)}");
            }
            else
            {
                ShowSpeechBubble("[SỔ TAY] Khoang chứa đang trống, hãy ra ngoài dọn tuyết.");
            }
        }

        public void RefreshUI()
        {
            UpgradeManager mgr = UpgradeManager.Instance;
            if (mgr == null)
                return;

            if (currentCoinsText != null)
                currentCoinsText.text = $"{UpgradeManager.FormatMoney(mgr.Money).Replace("$", string.Empty)} cr";

            RefreshQuickSellStrip(mgr);
            BuildActiveTabModels(mgr);

            if (activeModels.Count > 0)
                selectedIndex = Mathf.Clamp(selectedIndex, 0, activeModels.Count - 1);
            else
                selectedIndex = 0;

            UpdateSheetHeader(mgr);
            BindRows();
            if (activeModels.Count > 0)
                ApplyDetailCard(activeModels[selectedIndex]);
        }

        private void UpdateSheetHeader(UpgradeManager mgr)
        {
            if (sheetTitleText != null)
            {
                switch (activeTabIndex)
                {
                    case 0: sheetTitleText.text = "Dụng cụ Dọn Tuyết"; break;
                    case 1: sheetTitleText.text = "Nâng cấp Thiết Bị"; break;
                    case 2: sheetTitleText.text = "Robot & Trạm In"; break;
                    default: sheetTitleText.text = "Hồ sơ Thành Tựu"; break;
                }
            }

            if (sheetCountText != null)
            {
                if (activeTabIndex == 0)
                {
                    int unlocked = 0;
                    for (int i = 0; i < mgr.GetToolCount(); i++)
                        if (mgr.IsToolUnlocked(i)) unlocked++;
                    sheetCountText.text = $"ĐÃ MỞ {unlocked}/{mgr.GetToolCount()}";
                }
                else if (activeTabIndex == 3 && AchievementManager.Instance != null)
                {
                    int achUnlocked = 0;
                    for (int i = 0; i < AchievementManager.Instance.MilestoneCount; i++)
                        if (AchievementManager.Instance.IsUnlocked(i)) achUnlocked++;
                    sheetCountText.text = $"ĐẠT {achUnlocked}/{AchievementManager.Instance.MilestoneCount}";
                }
                else
                {
                    sheetCountText.text = $"MỤC {activeModels.Count}";
                }
            }
        }

        private void RefreshQuickSellStrip(UpgradeManager mgr)
        {
            if (mgr == null) return;

            SnowContainer bag = mgr.PlayerSnowContainer;
            int curCount = bag != null ? Mathf.FloorToInt(bag.CurrentSnow + 0.001f) : 0;
            int maxCount = bag != null ? Mathf.RoundToInt(bag.MaxCapacity) : 20;
            bool hasSnow = curCount > 0;
            double estMoney = mgr.EstimateBagSellMoney();

            if (bagStatusText != null)
                bagStatusText.text = $"KHOANG: {curCount:N0} / {maxCount:N0} cục";

            if (bagHintText != null)
                bagHintText.text = hasSnow
                    ? $"Quy đổi ~{UpgradeManager.FormatMoney(estMoney)} ($0.1/cục)"
                    : "Nạp tuyết tại Trạm để nhận tiền";

            if (sellAllButtonBg != null)
            {
                sellAllButtonBg.sprite = hasSnow ? sellReadySprite : sellEmptySprite;
                sellAllButtonBg.color = hasSnow ? Color.white : new Color(0.86f, 0.83f, 0.76f, 1f);
            }

            if (sellAllLabelText != null)
            {
                sellAllLabelText.text = hasSnow ? $"NẠP (+{UpgradeManager.FormatMoney(estMoney)})" : "NẠP TUYẾT";
                sellAllLabelText.color = hasSnow ? ColorInkDark : ColorInkMuted;
            }
        }

        private void BuildActiveTabModels(UpgradeManager mgr)
        {
            activeModels.Clear();
            if (activeTabIndex == 0) BuildToolsModels(mgr);
            else if (activeTabIndex == 1) BuildCharacterUpgradeModels(mgr);
            else if (activeTabIndex == 2) BuildAutomationModels(mgr);
            else BuildAchievementModels();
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
                bool afford = mgr.CanAfford(tool.unlockCost);
                float effectiveRadius = tool.baseRadius * mgr.GetRadiusMultiplier();
                float effectivePower = tool.baseClearSpeed * mgr.GetDigPowerMultiplier();

                string desc = !string.IsNullOrEmpty(tool.descriptionVi)
                    ? tool.descriptionVi
                    : $"Bán kính {effectiveRadius:F2}m, lực phá {effectivePower:F2}, tầm với {tool.reachDistance:F1}m.";

                string shortPrice;
                string btnText;
                string hint;
                bool errHint = false;
                ShopItemCard.ButtonVisualState state;

                if (equipped)
                {
                    shortPrice = "ĐANG DÙNG";
                    btnText = "ĐANG TRANG BỊ";
                    hint = "Thiết bị đang hoạt động trên tay";
                    state = ShopItemCard.ButtonVisualState.Equipped;
                }
                else if (unlocked)
                {
                    shortPrice = "ĐÃ MỞ";
                    btnText = "TRANG BỊ NGAY";
                    hint = "Nhấn Enter hoặc click để cầm ngay";
                    state = ShopItemCard.ButtonVisualState.EquipReady;
                }
                else if (!prereqMet)
                {
                    ToolData prev = mgr.GetTool(index - 1);
                    shortPrice = "KHÓA";
                    btnText = "CHƯA MỞ KHÓA";
                    hint = prev != null ? $"Cần chế tạo {prev.displayNameVi} trước" : "Chưa đủ điều kiện";
                    errHint = true;
                    state = ShopItemCard.ButtonVisualState.Locked;
                }
                else
                {
                    string costStr = $"{UpgradeManager.FormatMoney(tool.unlockCost).Replace("$", string.Empty)} cr";
                    shortPrice = costStr;
                    btnText = $"Chế tạo — {costStr}";
                    double missing = Math.Max(0.0, tool.unlockCost - mgr.Money);
                    hint = afford ? "Đủ tín dụng — sẵn sàng in 3D" : $"Còn thiếu {UpgradeManager.FormatMoney(missing)}";
                    errHint = !afford;
                    state = afford ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable;
                }

                activeModels.Add(new CardViewModel
                {
                    id = $"tool_{tool.toolId}",
                    categoryVi = "DỤNG CỤ CẦM TAY",
                    title = tool.displayNameVi,
                    description = desc,
                    icon = tool.icon,
                    shortPriceStatus = shortPrice,
                    levelLabel = unlocked ? "1 / 1" : "0 / 1",
                    currentLabel = $"{effectiveRadius:F1}m • lực {effectivePower:F1}",
                    nextLabel = unlocked ? "Đạt chuẩn" : $"Mở tầm {tool.reachDistance:F1}m",
                    priceLabel = tool.unlockCost <= 0 ? "Miễn phí" : $"{tool.unlockCost:N0} cr",
                    statusHint = hint,
                    isErrorHint = errHint,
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
                bool afford = mgr.CanAfford(cost);
                double missing = Math.Max(0.0, cost - mgr.Money);

                BuildStatFields(mgr, type, spec, level, isMax, out string desc, out string curVal, out string nextVal);
                string costStr = isMax ? "TỐI ĐA" : $"{cost:N0} cr";

                activeModels.Add(new CardViewModel
                {
                    id = cardId,
                    categoryVi = "NÂNG CẤP GIÁP & KỸ THUẬT",
                    title = spec.displayNameVi,
                    description = desc,
                    icon = icon,
                    shortPriceStatus = costStr,
                    levelLabel = $"{level} / {spec.maxLevel}",
                    currentLabel = curVal,
                    nextLabel = nextVal,
                    priceLabel = costStr,
                    statusHint = isMax ? "Đã đạt cấp tối đa" : (afford ? "Đủ tín dụng nâng cấp" : $"Còn thiếu {UpgradeManager.FormatMoney(missing)}"),
                    isErrorHint = !isMax && !afford,
                    buttonText = isMax ? "ĐẠT TỐI ĐA" : $"Nâng cấp — {costStr}",
                    buttonState = isMax
                        ? ShopItemCard.ButtonVisualState.Maxed
                        : (afford ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable),
                    onAction = () =>
                    {
                        mgr.TryUpgradeStat(type, out ShopActionResult res);
                        return res;
                    }
                });
            }
        }

        private static void BuildStatFields(
            UpgradeManager mgr,
            StatUpgradeType type,
            StatUpgradeSpec spec,
            int level,
            bool isMax,
            out string desc,
            out string curVal,
            out string nextVal)
        {
            switch (type)
            {
                case StatUpgradeType.DigPower:
                {
                    int cur = Mathf.RoundToInt(level * spec.bonusPerLevel);
                    int nxt = Mathf.RoundToInt((level + 1) * spec.bonusPerLevel);
                    desc = "Tăng công suất mô-tơ & lực cắt băng cho mọi dụng cụ.";
                    curVal = $"+{cur}%";
                    nextVal = isMax ? "Tối đa" : $"+{nxt}%";
                    break;
                }
                case StatUpgradeType.ClearingRadius:
                {
                    int cur = Mathf.RoundToInt(level * spec.bonusPerLevel);
                    int nxt = Mathf.RoundToInt((level + 1) * spec.bonusPerLevel);
                    desc = "Mở rộng bề rộng đầu quét & luồng hút tuyết ngoài sân.";
                    curVal = $"+{cur}%";
                    nextVal = isMax ? "Tối đa" : $"+{nxt}%";
                    break;
                }
                case StatUpgradeType.BagCapacity:
                {
                    float cur = mgr.GetCurrentBagCapacity();
                    float nxt = spec.GetCustomValueOrFallback(level + 1, cur);
                    desc = "Mở rộng khoang nén tuyết đeo lưng, giảm số lần quay về trạm.";
                    curVal = $"{cur:N0} cục";
                    nextVal = isMax ? "Tối đa" : $"{nxt:N0} cục";
                    break;
                }
                case StatUpgradeType.MoveSpeed:
                {
                    float cur = mgr.GetCurrentMoveSpeed();
                    desc = "Nâng cấp đế giày bám băng cho tốc độ di chuyển nhanh hơn.";
                    curVal = $"{cur:F1} m/s";
                    nextVal = isMax ? "Tối đa" : $"{(cur + spec.bonusPerLevel):F1} m/s";
                    break;
                }
                default:
                {
                    float curResist = (1f - mgr.GetColdDrainMultiplier()) * 100f;
                    float factor = Mathf.Clamp(1f - spec.bonusPerLevel * 0.01f, 0.5f, 0.99f);
                    float nxtResist = (1f - Mathf.Pow(factor, level + 1)) * 100f;
                    desc = "Gia cố lớp cách nhiệt Bắc Cực giúp chịu rét lâu hơn.";
                    curVal = $"{curResist:F0}% kháng";
                    nextVal = isMax ? "Tối đa" : $"{nxtResist:F0}% kháng";
                    break;
                }
            }
        }

        private void BuildAutomationModels(UpgradeManager mgr)
        {
            RobotSpawner spawner = mgr.RobotSpawner;
            int botCount = spawner != null ? spawner.RobotCount : 0;
            int maxBots = spawner != null ? spawner.MaxRobots : 5;
            bool isMaxBots = botCount >= maxBots;
            int botCost = spawner != null ? spawner.GetNextRobotCost() : 180;
            bool affordBot = mgr.CanAfford(botCost);

            activeModels.Add(new CardViewModel
            {
                id = "auto_snowbot",
                categoryVi = "TỰ ĐỘNG HÓA",
                title = "Robot SnowBot",
                description = "Đơn vị robot tự hành thu gom tuyết ngoài sân và mang về Trạm quy đổi tiền liên tục.",
                icon = iconSnowBot,
                shortPriceStatus = isMaxBots ? "TỐI ĐA" : $"{botCost:N0} cr",
                levelLabel = $"{botCount} / {maxBots}",
                currentLabel = $"{botCount} robot",
                nextLabel = isMaxBots ? "Đủ đội hình" : $"{botCount + 1} robot",
                priceLabel = isMaxBots ? "Tối đa" : $"{botCost:N0} cr",
                statusHint = isMaxBots ? "Đã đạt giới hạn robot" : (affordBot ? "Sẵn sàng xuất xưởng" : $"Còn thiếu {UpgradeManager.FormatMoney(botCost - mgr.Money)}"),
                isErrorHint = !isMaxBots && !affordBot,
                buttonText = isMaxBots ? "ĐẠT TỐI ĐA" : $"Đặt Robot — {botCost:N0} cr",
                buttonState = isMaxBots ? ShopItemCard.ButtonVisualState.Maxed : (affordBot ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable),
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
            bool affordUpg = mgr.CanAfford(upgCost);

            activeModels.Add(new CardViewModel
            {
                id = "auto_robot_upgrade",
                categoryVi = "TỰ ĐỘNG HÓA",
                title = "Nâng cấp Robot",
                description = "Tăng tốc độ chạy, bán kính dọn, sức chứa khoang và hệ số thưởng cho toàn bộ SnowBot.",
                icon = iconRobotUpgrade,
                shortPriceStatus = !hasAnyBot ? "KHÓA" : (isMaxUpg ? "TỐI ĐA" : $"{upgCost:N0} cr"),
                levelLabel = $"{upgLvl} / {maxUpg}",
                currentLabel = spawner != null ? $"{spawner.GetCurrentRobotSpeed():F1}m/s • x{spawner.GetCurrentCoinMultiplier():F2}" : "-",
                nextLabel = isMaxUpg ? "Tối đa" : $"Cấp {upgLvl + 1}",
                priceLabel = !hasAnyBot ? "Cần 1 Bot" : (isMaxUpg ? "Tối đa" : $"{upgCost:N0} cr"),
                statusHint = !hasAnyBot ? "Cần sở hữu ít nhất 1 Robot trước" : (isMaxUpg ? "Đã tối ưu" : (affordUpg ? "Sẵn sàng nâng cấp" : $"Còn thiếu {UpgradeManager.FormatMoney(upgCost - mgr.Money)}")),
                isErrorHint = !hasAnyBot || (!isMaxUpg && !affordUpg),
                buttonText = !hasAnyBot ? "CHƯA MỞ KHÓA" : (isMaxUpg ? "ĐẠT TỐI ĐA" : $"Nâng cấp — {upgCost:N0} cr"),
                buttonState = !hasAnyBot ? ShopItemCard.ButtonVisualState.Locked : (isMaxUpg ? ShopItemCard.ButtonVisualState.Maxed : (affordUpg ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable)),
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
            bool affordBeacon = mgr.CanAfford(beaconCost);

            activeModels.Add(new CardViewModel
            {
                id = "auto_heatbeacon",
                categoryVi = "SINH TỒN BẮC CỰC",
                title = "Cột sưởi di động [F]",
                description = "Bấm [F] ngoài trời để cắm trụ sưởi ấm bán kính 5m, hồi thân nhiệt +26%/s giúp thám hiểm xa.",
                icon = iconHeatBeacon,
                shortPriceStatus = isMaxBeacons ? "TỐI ĐA" : $"{beaconCost:N0} cr",
                levelLabel = $"{beaconsOwned} / {maxBeacons}",
                currentLabel = $"Sẵn đặt: {mgr.HeatBeaconsAvailable} trụ",
                nextLabel = isMaxBeacons ? "Tối đa" : $"{beaconsOwned + 1} trụ",
                priceLabel = isMaxBeacons ? "Tối đa" : $"{beaconCost:N0} cr",
                statusHint = isMaxBeacons ? "Đã mua đủ số trụ tối đa" : (affordBeacon ? "Sẵn sàng chế tạo" : $"Còn thiếu {UpgradeManager.FormatMoney(beaconCost - mgr.Money)}"),
                isErrorHint = !isMaxBeacons && !affordBeacon,
                buttonText = isMaxBeacons ? "ĐẠT TỐI ĐA" : $"Chế tạo — {beaconCost:N0} cr",
                buttonState = isMaxBeacons ? ShopItemCard.ButtonVisualState.Maxed : (affordBeacon ? ShopItemCard.ButtonVisualState.Affordable : ShopItemCard.ButtonVisualState.Unaffordable),
                onAction = () =>
                {
                    mgr.TryBuyHeatBeacon(out ShopActionResult res);
                    return res;
                }
            });
        }

        private void BuildAchievementModels()
        {
            AchievementManager am = AchievementManager.Instance;
            if (am == null) return;

            long dug = am.TotalSnowballsDug;
            int count = am.MilestoneCount;
            for (int i = 0; i < count; i++)
            {
                AchievementManager.MilestoneSpec m = am.GetMilestone(i);
                bool unlocked = am.IsUnlocked(i);
                activeModels.Add(new CardViewModel
                {
                    id = $"ach_{m.id}",
                    categoryVi = "CỘT MỐC HÀNH TINH BĂNG",
                    title = m.titleVi,
                    description = m.descriptionVi,
                    icon = iconAchievement != null ? iconAchievement : iconDigPower,
                    shortPriceStatus = unlocked ? "ĐÃ ĐẠT" : $"{AchievementManager.FormatCount(m.targetSnowballs)}",
                    levelLabel = unlocked ? "Hoàn tất" : "Đang tiến hành",
                    currentLabel = $"{AchievementManager.FormatCount(dug)} cục",
                    nextLabel = $"{AchievementManager.FormatCount(m.targetSnowballs)} cục",
                    priceLabel = $"Thưởng +{m.rewardMoney:N0} cr",
                    statusHint = unlocked ? "Đã nhận thưởng cột mốc" : "Tiếp tục dọn tuyết ngoài sân",
                    isErrorHint = false,
                    buttonText = unlocked ? "ĐÃ HOÀN THÀNH" : $"Mục tiêu {AchievementManager.FormatCount(m.targetSnowballs)}",
                    buttonState = unlocked ? ShopItemCard.ButtonVisualState.Equipped : ShopItemCard.ButtonVisualState.Maxed,
                    onAction = () => ShopActionResult.Equipped
                });
            }
        }

        private void BindRows()
        {
            if (manualRows == null) return;
            for (int i = 0; i < manualRows.Length; i++)
            {
                FieldManualRow row = manualRows[i];
                if (row == null) continue;

                if (i < activeModels.Count)
                {
                    row.gameObject.SetActive(true);
                    CardViewModel vm = activeModels[i];
                    row.Configure(
                        i,
                        vm.id,
                        vm.title,
                        vm.icon,
                        vm.shortPriceStatus,
                        vm.buttonState,
                        i == selectedIndex,
                        i < activeModels.Count - 1);
                }
                else
                {
                    row.gameObject.SetActive(false);
                }
            }
        }

        private void UpdateRowSelectionVisuals()
        {
            if (manualRows == null) return;
            for (int i = 0; i < manualRows.Length; i++)
            {
                if (manualRows[i] != null && manualRows[i].gameObject.activeSelf)
                    manualRows[i].SetSelected(i == selectedIndex);
            }
        }

        private void ApplyDetailCard(CardViewModel vm)
        {
            if (detailIconImage != null)
            {
                detailIconImage.sprite = vm.icon;
                detailIconImage.enabled = vm.icon != null;
            }
            if (detailCategoryText != null) detailCategoryText.text = vm.categoryVi;
            if (detailTitleText != null) detailTitleText.text = vm.title;
            if (detailDescText != null) detailDescText.text = vm.description;
            if (detailLevelValueText != null) detailLevelValueText.text = vm.levelLabel;
            if (detailCurrentValueText != null) detailCurrentValueText.text = vm.currentLabel;
            if (detailNextValueText != null) detailNextValueText.text = vm.nextLabel;
            if (detailPriceValueText != null) detailPriceValueText.text = vm.priceLabel;

            if (detailStatusHintText != null)
            {
                detailStatusHintText.text = vm.statusHint;
                detailStatusHintText.color = vm.isErrorHint ? ColorErrorCoral : ColorCyanHint;
            }

            if (detailActionButtonText != null)
            {
                detailActionButtonText.text = vm.buttonText;
                detailActionButtonText.color = vm.buttonState == ShopItemCard.ButtonVisualState.Locked
                    ? ColorInkMuted
                    : ColorInkDark;
            }

            if (detailActionButtonBg != null)
            {
                switch (vm.buttonState)
                {
                    case ShopItemCard.ButtonVisualState.Equipped:
                        detailActionButtonBg.sprite = ctaEquippedSprite != null ? ctaEquippedSprite : ctaGoldSprite;
                        break;
                    case ShopItemCard.ButtonVisualState.EquipReady:
                        detailActionButtonBg.sprite = ctaCyanSprite != null ? ctaCyanSprite : ctaGoldSprite;
                        break;
                    case ShopItemCard.ButtonVisualState.Locked:
                    case ShopItemCard.ButtonVisualState.Maxed:
                    case ShopItemCard.ButtonVisualState.Unaffordable:
                        detailActionButtonBg.sprite = ctaLockedSprite != null ? ctaLockedSprite : ctaGoldSprite;
                        break;
                    default:
                        detailActionButtonBg.sprite = ctaGoldSprite;
                        break;
                }
                detailActionButtonBg.color = Color.white;
            }
        }

        private void HandleRowHovered(FieldManualRow row)
        {
            if (row == null) return;
            SelectRow(row.RowIndex);
        }

        private void HandleRowClicked(FieldManualRow row)
        {
            if (row == null) return;
            if (selectedIndex != row.RowIndex)
                SelectRow(row.RowIndex);
            else
                ExecuteSelectedItemAction();
        }

        public void ExecuteSelectedItemAction()
        {
            if (selectedIndex < 0 || selectedIndex >= activeModels.Count)
                return;

            CardViewModel vm = activeModels[selectedIndex];
            FieldManualRow activeRow = (manualRows != null && selectedIndex < manualRows.Length)
                ? manualRows[selectedIndex]
                : null;

            ShopActionResult result = vm.onAction != null ? vm.onAction.Invoke() : ShopActionResult.Unavailable;
            switch (result)
            {
                case ShopActionResult.Success:
                    RefreshUI();
                    activeRow?.PlayPurchasePunch();
                    if (detailCardRoot != null) FeedbackManager.Instance?.PunchScale(detailCardRoot, 1.04f, 0.16f);
                    if (coinPillTransform != null) FeedbackManager.Instance?.PunchScale(coinPillTransform, 1.12f, 0.16f);
                    OnItemCrafted?.Invoke(vm.id);
                    ShowSpeechBubble($"[HOÀN TẤT] Đã in 3D & kích hoạt: {vm.title}");
                    break;

                case ShopActionResult.Equipped:
                    RefreshUI();
                    activeRow?.PlayPurchasePunch();
                    OnItemCrafted?.Invoke(vm.id);
                    ShowSpeechBubble($"[TRANG BỊ] Đang sử dụng: {vm.title}");
                    break;

                case ShopActionResult.InsufficientCoins:
                    activeRow?.PlayRejectShake();
                    if (detailCardRoot != null) FeedbackManager.Instance?.PunchScale(detailCardRoot, 0.97f, 0.14f);
                    ShowSpeechBubble("[SỔ TAY] Chưa đủ tín dụng để chế tạo mục này.");
                    break;

                case ShopActionResult.LockedPrerequisite:
                    activeRow?.PlayRejectShake();
                    ShowSpeechBubble("[SỔ TAY] Cần mở khóa thiết bị bậc trước.");
                    break;

                case ShopActionResult.MaxLevel:
                    activeRow?.PlayRejectShake();
                    ShowSpeechBubble("[SỔ TAY] Thiết bị đã đạt cấp độ tối đa.");
                    break;
            }
        }

        private void ShowSpeechBubble(string message)
        {
            if (speechBubbleRoot == null || speechBubbleText == null)
                return;

            speechBubbleText.text = message;
            speechBubbleRoot.gameObject.SetActive(true);
            speechBubbleRoot.localScale = Vector3.one * 0.80f;
            bubbleTimer = BubbleVisibleDuration;
            bubbleAnimTimer = 0.18f;
        }
    }
}
