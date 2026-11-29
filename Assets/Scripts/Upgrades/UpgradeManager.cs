using System;
using UnityEngine;
using CleanSnow.AI;
using CleanSnow.Audio;
using CleanSnow.Core;
using CleanSnow.Player;
using CleanSnow.Snow;
using CleanSnow.Vehicles;

namespace CleanSnow.Upgrades
{
    /// <summary>
    /// Manages player Coins, tools, stat upgrades, autonomous Robots, and the Snow Plow Truck.
    /// </summary>
    public class UpgradeManager : MonoBehaviour
    {
        public static UpgradeManager Instance { get; private set; }

        [Header("Configs")]
        [SerializeField] private ToolData bareHandsTool;
        [SerializeField] private ToolData snowShovelTool;
        [SerializeField] private ToolData snowBlowerTool;
        [SerializeField] private UpgradeConfig config;

        [Header("Player References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private SnowClearerAgent playerClearer;
        [SerializeField] private SnowContainer playerSnowContainer;
        [SerializeField] private PlayerToolVisual playerToolVisual;
        [SerializeField] private PlayerTemperature playerTemperature;

        [Header("Stage 3 Automation & Vehicles")]
        [SerializeField] private RobotSpawner robotSpawner;
        [SerializeField] private SnowPlowTruck snowPlowTruck;
        [SerializeField] private int truckUnlockCost = 260;

        public int Coins { get; private set; }
        public bool IsShovelUnlocked { get; private set; }
        public bool IsBlowerUnlocked { get; private set; }
        public bool IsTruckUnlocked { get; private set; }
        public int TruckUnlockCost => truckUnlockCost;
        public RobotSpawner RobotSpawner => robotSpawner;
        public SnowPlowTruck SnowPlowTruck => snowPlowTruck;
        public ToolData CurrentTool { get; private set; }
        public ToolData SnowShovelTool => snowShovelTool;
        public ToolData SnowBlowerTool => snowBlowerTool;

        public int RadiusLevel { get; private set; }
        public int CapacityLevel { get; private set; }
        public int SpeedLevel { get; private set; }
        public int ThermalSuitLevel { get; private set; }

        public event Action<int> OnCoinsChanged;
        public event Action OnUpgradesChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            CurrentTool = bareHandsTool;
        }

        private void Start()
        {
            ApplyStatsToPlayer();
            OnCoinsChanged?.Invoke(Coins);
            OnUpgradesChanged?.Invoke();
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0)
                return;

            Coins += amount;
            OnCoinsChanged?.Invoke(Coins);
            OnUpgradesChanged?.Invoke();
        }

        public bool TrySpendCoins(int amount)
        {
            if (amount < 0 || Coins < amount)
                return false;

            if (amount > 0)
            {
                Coins -= amount;
                OnCoinsChanged?.Invoke(Coins);
                OnUpgradesChanged?.Invoke();
            }

            return true;
        }

        public bool TryUnlockShovel()
        {
            if (IsShovelUnlocked || snowShovelTool == null)
                return false;

            if (Coins < snowShovelTool.unlockCost)
                return false;

            Coins -= snowShovelTool.unlockCost;
            IsShovelUnlocked = true;
            if (!IsBlowerUnlocked)
                CurrentTool = snowShovelTool;

            ApplyStatsToPlayer();
            AudioManager.Instance?.PlayUpgradeBuy();
            FeedbackManager.Instance?.PlayToolUnlockFeedback();
            OnCoinsChanged?.Invoke(Coins);
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryUnlockBlower()
        {
            if (!IsShovelUnlocked || IsBlowerUnlocked || snowBlowerTool == null)
                return false;

            if (Coins < snowBlowerTool.unlockCost)
                return false;

            Coins -= snowBlowerTool.unlockCost;
            IsBlowerUnlocked = true;
            CurrentTool = snowBlowerTool;

            ApplyStatsToPlayer();
            AudioManager.Instance?.PlayUpgradeBuy();
            FeedbackManager.Instance?.PlayToolUnlockFeedback();
            OnCoinsChanged?.Invoke(Coins);
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryBuyRobot()
        {
            if (robotSpawner == null || robotSpawner.RobotCount >= robotSpawner.MaxRobots)
                return false;

            int cost = robotSpawner.GetNextRobotCost();
            if (Coins < cost)
                return false;

            if (robotSpawner.SpawnOneRobot() == null)
                return false;

            Coins -= cost;
            AudioManager.Instance?.PlayUpgradeBuy();
            FeedbackManager.Instance?.PlayToolUnlockFeedback();
            OnCoinsChanged?.Invoke(Coins);
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryUpgradeRobotSpeed()
        {
            if (robotSpawner == null || robotSpawner.RobotSpeedLevel >= robotSpawner.MaxSpeedLevel)
                return false;

            int cost = robotSpawner.GetNextSpeedCost();
            if (Coins < cost)
                return false;

            Coins -= cost;
            robotSpawner.IncrementSpeedLevel();
            AudioManager.Instance?.PlayUpgradeBuy();
            OnCoinsChanged?.Invoke(Coins);
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryUnlockTruck()
        {
            if (IsTruckUnlocked || snowPlowTruck == null)
                return false;

            if (Coins < truckUnlockCost)
                return false;

            Coins -= truckUnlockCost;
            IsTruckUnlocked = true;
            snowPlowTruck.UnlockAndActivate();
            AudioManager.Instance?.PlayUpgradeBuy();
            FeedbackManager.Instance?.PlayToolUnlockFeedback();
            OnCoinsChanged?.Invoke(Coins);
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryUpgradeStat(StatUpgradeType type)
        {
            StatUpgradeSpec spec = GetSpec(type);
            int level = GetStatLevel(type);
            if (level >= spec.maxLevel)
                return false;

            int cost = spec.GetCostForLevel(level);
            if (Coins < cost)
                return false;

            Coins -= cost;
            switch (type)
            {
                case StatUpgradeType.ClearingRadius:
                    RadiusLevel++;
                    break;
                case StatUpgradeType.BagCapacity:
                    CapacityLevel++;
                    break;
                case StatUpgradeType.MoveSpeed:
                    SpeedLevel++;
                    break;
                case StatUpgradeType.ThermalSuit:
                    ThermalSuitLevel++;
                    break;
            }

            ApplyStatsToPlayer();
            AudioManager.Instance?.PlayUpgradeBuy();
            OnCoinsChanged?.Invoke(Coins);
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public int GetStatLevel(StatUpgradeType type)
        {
            switch (type)
            {
                case StatUpgradeType.ClearingRadius: return RadiusLevel;
                case StatUpgradeType.BagCapacity: return CapacityLevel;
                case StatUpgradeType.MoveSpeed: return SpeedLevel;
                case StatUpgradeType.ThermalSuit: return ThermalSuitLevel;
                default: return 0;
            }
        }

        public StatUpgradeSpec GetSpec(StatUpgradeType type)
        {
            if (config == null)
                return default;

            switch (type)
            {
                case StatUpgradeType.ClearingRadius: return config.radiusSpec;
                case StatUpgradeType.BagCapacity: return config.capacitySpec;
                case StatUpgradeType.MoveSpeed: return config.speedSpec;
                case StatUpgradeType.ThermalSuit: return config.thermalSuitSpec;
                default: return default;
            }
        }

        public float GetCurrentClearingRadius()
        {
            float baseRadius = CurrentTool != null ? CurrentTool.baseRadius : 1.4f;
            float bonus = config != null ? RadiusLevel * config.radiusSpec.bonusPerLevel : 0f;
            return baseRadius + bonus;
        }

        public float GetCurrentClearPower()
        {
            return CurrentTool != null ? CurrentTool.baseClearSpeed : 1.8f;
        }

        public float GetCurrentBagCapacity()
        {
            float baseCap = config != null ? config.baseBagCapacity : 22f;
            float bonus = config != null ? CapacityLevel * config.capacitySpec.bonusPerLevel : 0f;
            return baseCap + bonus;
        }

        public float GetCurrentMoveSpeed()
        {
            float baseSpeed = config != null ? config.baseMoveSpeed : 6.5f;
            float bonus = config != null ? SpeedLevel * config.speedSpec.bonusPerLevel : 0f;
            return baseSpeed + bonus;
        }

        public float GetColdDrainMultiplier()
        {
            float reductionPerLevel = config != null ? config.thermalSuitSpec.bonusPerLevel * 0.01f : 0.13f;
            float factor = Mathf.Clamp(1f - reductionPerLevel, 0.5f, 0.99f);
            return Mathf.Pow(factor, ThermalSuitLevel);
        }

        public void ApplyStatsToPlayer()
        {
            if (playerController != null)
                playerController.SetMoveSpeed(GetCurrentMoveSpeed());

            if (playerClearer != null)
            {
                bool isCone = CurrentTool != null && CurrentTool.clearingShape == "Cone";
                float reach = isCone ? 4.6f : 3.8f;
                playerClearer.SetToolProfile(GetCurrentClearingRadius(), GetCurrentClearPower(), reach, isCone);
            }

            if (playerSnowContainer != null)
                playerSnowContainer.SetMaxCapacity(GetCurrentBagCapacity());

            if (playerToolVisual != null && CurrentTool != null)
                playerToolVisual.SetTool(CurrentTool.toolId);

            if (playerTemperature == null && playerController != null)
                playerTemperature = playerController.GetComponent<PlayerTemperature>();

            if (playerTemperature != null)
                playerTemperature.SetColdDrainMultiplier(GetColdDrainMultiplier());
        }
    }
}
