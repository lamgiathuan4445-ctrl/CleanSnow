using TMPro;
using UnityEngine;
using CleanSnow.AI;
using CleanSnow.Core;
using CleanSnow.Upgrades;

namespace CleanSnow.UI
{
    /// <summary>
    /// Upgrade shop panel for Tools, Stats, Autonomous Robots, and Snow Plow Truck.
    /// </summary>
    public class UpgradePanelUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text currentCoinsText;
        [SerializeField] private UnityEngine.UI.Button closeButton;

        [Header("Shovel Unlock")]
        [SerializeField] private UnityEngine.UI.Button shovelButton;
        [SerializeField] private TMP_Text shovelStatusText;
        [SerializeField] private TMP_Text shovelPriceText;

        [Header("Snow Blower Unlock (Stage 2)")]
        [SerializeField] private UnityEngine.UI.Button blowerButton;
        [SerializeField] private TMP_Text blowerStatusText;
        [SerializeField] private TMP_Text blowerPriceText;

        [Header("Clearing Radius")]
        [SerializeField] private UnityEngine.UI.Button radiusButton;
        [SerializeField] private TMP_Text radiusLevelText;
        [SerializeField] private TMP_Text radiusPriceText;

        [Header("Bag Capacity")]
        [SerializeField] private UnityEngine.UI.Button capacityButton;
        [SerializeField] private TMP_Text capacityLevelText;
        [SerializeField] private TMP_Text capacityPriceText;

        [Header("Move Speed")]
        [SerializeField] private UnityEngine.UI.Button speedButton;
        [SerializeField] private TMP_Text speedLevelText;
        [SerializeField] private TMP_Text speedPriceText;

        [Header("Thermal Suit")]
        [SerializeField] private UnityEngine.UI.Button thermalSuitButton;
        [SerializeField] private TMP_Text thermalSuitLevelText;
        [SerializeField] private TMP_Text thermalSuitPriceText;

        [Header("Stage 3 Automation & Vehicles")]
        [SerializeField] private UnityEngine.UI.Button robotButton;
        [SerializeField] private TMP_Text robotStatusText;
        [SerializeField] private TMP_Text robotPriceText;

        [SerializeField] private UnityEngine.UI.Button robotSpeedButton;
        [SerializeField] private TMP_Text robotSpeedStatusText;
        [SerializeField] private TMP_Text robotSpeedPriceText;

        [SerializeField] private UnityEngine.UI.Button truckButton;
        [SerializeField] private TMP_Text truckStatusText;
        [SerializeField] private TMP_Text truckPriceText;

        private void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(() => GameManager.Instance?.CloseUpgradePanel());

            if (shovelButton != null)
                shovelButton.onClick.AddListener(OnClickUnlockShovel);

            if (blowerButton != null)
                blowerButton.onClick.AddListener(OnClickUnlockBlower);

            if (radiusButton != null)
                radiusButton.onClick.AddListener(() => OnClickUpgradeStat(StatUpgradeType.ClearingRadius, radiusButton));

            if (capacityButton != null)
                capacityButton.onClick.AddListener(() => OnClickUpgradeStat(StatUpgradeType.BagCapacity, capacityButton));

            if (speedButton != null)
                speedButton.onClick.AddListener(() => OnClickUpgradeStat(StatUpgradeType.MoveSpeed, speedButton));

            if (thermalSuitButton != null)
                thermalSuitButton.onClick.AddListener(() => OnClickUpgradeStat(StatUpgradeType.ThermalSuit, thermalSuitButton));

            if (robotButton != null)
                robotButton.onClick.AddListener(OnClickBuyRobot);

            if (robotSpeedButton != null)
                robotSpeedButton.onClick.AddListener(OnClickUpgradeRobotSpeed);

            if (truckButton != null)
                truckButton.onClick.AddListener(OnClickUnlockTruck);
        }

        private void OnEnable()
        {
            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
                UpgradeManager.Instance.OnCoinsChanged += HandleCoinsChanged;
                UpgradeManager.Instance.OnUpgradesChanged -= RefreshUI;
                UpgradeManager.Instance.OnUpgradesChanged += RefreshUI;
            }
        }

        private void Start()
        {
            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
                UpgradeManager.Instance.OnCoinsChanged += HandleCoinsChanged;
                UpgradeManager.Instance.OnUpgradesChanged -= RefreshUI;
                UpgradeManager.Instance.OnUpgradesChanged += RefreshUI;
                RefreshUI();
            }
        }

        private void OnDisable()
        {
            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
                UpgradeManager.Instance.OnUpgradesChanged -= RefreshUI;
            }
        }

        public void SetVisible(bool visible)
        {
            if (panelRoot != null)
                panelRoot.SetActive(visible);

            if (visible)
                RefreshUI();
        }

        private void HandleCoinsChanged(int _)
        {
            if (panelRoot != null && panelRoot.activeSelf)
                RefreshUI();
        }

        private void OnClickUnlockShovel()
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.TryUnlockShovel())
                PulsePurchase(shovelButton);
        }

        private void OnClickUnlockBlower()
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.TryUnlockBlower())
                PulsePurchase(blowerButton);
        }

        private void OnClickUpgradeStat(StatUpgradeType type, UnityEngine.UI.Button sourceButton)
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.TryUpgradeStat(type))
                PulsePurchase(sourceButton);
        }

        private void OnClickBuyRobot()
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.TryBuyRobot())
                PulsePurchase(robotButton);
        }

        private void OnClickUpgradeRobotSpeed()
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.TryUpgradeRobotSpeed())
                PulsePurchase(robotSpeedButton);
        }

        private void OnClickUnlockTruck()
        {
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.TryUnlockTruck())
                PulsePurchase(truckButton);
        }

        private void PulsePurchase(UnityEngine.UI.Button btn)
        {
            RefreshUI();
            if (btn != null) FeedbackManager.Instance?.PunchScale(btn.transform, 1.12f, 0.16f);
            if (currentCoinsText != null) FeedbackManager.Instance?.PunchScale(currentCoinsText.transform, 1.12f, 0.16f);
        }

        public void RefreshUI()
        {
            UpgradeManager mgr = UpgradeManager.Instance;
            if (mgr == null)
                return;

            if (currentCoinsText != null)
                currentCoinsText.text = $"Số dư hiện tại: {mgr.Coins} Xu";

            // Shovel
            if (mgr.SnowShovelTool != null)
            {
                bool unlocked = mgr.IsShovelUnlocked;
                int cost = mgr.SnowShovelTool.unlockCost;

                if (shovelStatusText != null)
                {
                    shovelStatusText.text = unlocked
                        ? "Xẻng xúc tuyết (Đã sở hữu)"
                        : "Xẻng xúc tuyết (Xúc rộng & nhanh hơn)";
                }

                if (shovelPriceText != null)
                    shovelPriceText.text = unlocked ? "ĐÃ MUA" : $"{cost} Xu";

                if (shovelButton != null)
                    shovelButton.interactable = !unlocked && mgr.Coins >= cost;
            }

            // Snow Blower (Stage 2)
            if (mgr.SnowBlowerTool != null)
            {
                bool unlocked = mgr.IsBlowerUnlocked;
                bool shovelReady = mgr.IsShovelUnlocked;
                int cost = mgr.SnowBlowerTool.unlockCost;

                if (blowerStatusText != null)
                {
                    if (unlocked)
                        blowerStatusText.text = "Máy thổi tuyết (Đã sở hữu)";
                    else if (!shovelReady)
                        blowerStatusText.text = "Máy thổi tuyết (Mở khóa Xẻng trước)";
                    else
                        blowerStatusText.text = "Máy thổi tuyết (Thổi nón rộng & phá tuyết dày)";
                }

                if (blowerPriceText != null)
                    blowerPriceText.text = unlocked ? "ĐÃ MUA" : $"{cost} Xu";

                if (blowerButton != null)
                    blowerButton.interactable = shovelReady && !unlocked && mgr.Coins >= cost;
            }

            RefreshStatRow(mgr, StatUpgradeType.ClearingRadius, radiusButton, radiusLevelText, radiusPriceText);
            RefreshStatRow(mgr, StatUpgradeType.BagCapacity, capacityButton, capacityLevelText, capacityPriceText);
            RefreshStatRow(mgr, StatUpgradeType.MoveSpeed, speedButton, speedLevelText, speedPriceText);
            RefreshStatRow(mgr, StatUpgradeType.ThermalSuit, thermalSuitButton, thermalSuitLevelText, thermalSuitPriceText);

            // Stage 3: Autonomous Robots
            RobotSpawner spawner = mgr.RobotSpawner;
            if (spawner != null)
            {
                bool isMaxRobots = spawner.RobotCount >= spawner.MaxRobots;
                int robotCost = spawner.GetNextRobotCost();

                if (robotStatusText != null)
                    robotStatusText.text = $"Robot tự động ({spawner.RobotCount}/{spawner.MaxRobots})";

                if (robotPriceText != null)
                    robotPriceText.text = isMaxRobots ? "TỐI ĐA" : $"{robotCost} Xu";

                if (robotButton != null)
                    robotButton.interactable = !isMaxRobots && mgr.Coins >= robotCost;

                bool isMaxSpeed = spawner.RobotSpeedLevel >= spawner.MaxSpeedLevel;
                int speedCost = spawner.GetNextSpeedCost();

                if (robotSpeedStatusText != null)
                    robotSpeedStatusText.text = $"Tốc độ Robot (Cấp {spawner.RobotSpeedLevel}/{spawner.MaxSpeedLevel})";

                if (robotSpeedPriceText != null)
                    robotSpeedPriceText.text = isMaxSpeed ? "TỐI ĐA" : $"{speedCost} Xu";

                if (robotSpeedButton != null)
                    robotSpeedButton.interactable = !isMaxSpeed && mgr.Coins >= speedCost;
            }

            // Stage 3: Snow Plow Truck
            bool truckUnlocked = mgr.IsTruckUnlocked;
            if (truckStatusText != null)
            {
                truckStatusText.text = truckUnlocked
                    ? "Xe tải ủi tuyết (Đã mở khóa - Nhấn [E] gần xe)"
                    : "Xe tải ủi tuyết (Ủi tuyết dày cực nhanh)";
            }

            if (truckPriceText != null)
                truckPriceText.text = truckUnlocked ? "ĐÃ MUA" : $"{mgr.TruckUnlockCost} Xu";

            if (truckButton != null)
                truckButton.interactable = !truckUnlocked && mgr.Coins >= mgr.TruckUnlockCost;
        }

        private void RefreshStatRow(
            UpgradeManager mgr,
            StatUpgradeType type,
            UnityEngine.UI.Button button,
            TMP_Text levelText,
            TMP_Text priceText)
        {
            StatUpgradeSpec spec = mgr.GetSpec(type);
            int level = mgr.GetStatLevel(type);
            bool isMax = level >= spec.maxLevel;
            int cost = spec.GetCostForLevel(level);

            if (levelText != null)
                levelText.text = $"{spec.displayNameVi}  (Cấp {level}/{spec.maxLevel})";

            if (priceText != null)
                priceText.text = isMax ? "TỐI ĐA" : $"{cost} Xu";

            if (button != null)
                button.interactable = !isMax && mgr.Coins >= cost;
        }
    }
}

