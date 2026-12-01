using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CleanSnow.AI;
using CleanSnow.Audio;
using CleanSnow.Core;
using CleanSnow.Player;
using CleanSnow.Snow;
using CleanSnow.UI;
using CleanSnow.Vehicles;

namespace CleanSnow.Upgrades
{
    public enum ShopActionResult
    {
        Success,
        Equipped,
        LockedPrerequisite,
        InsufficientCoins,
        MaxLevel,
        ComingSoon,
        Unavailable
    }

    /// <summary>
    /// Manages player Coins, 5-tool catalog & hotkeys (1-5), percentage & stat upgrades,
    /// autonomous SnowBots, Snow Plow Truck, and portable HeatBeacons ([F]).
    /// </summary>
    public class UpgradeManager : MonoBehaviour
    {
        public static UpgradeManager Instance { get; private set; }

        [Header("5-Tool Catalog")]
        [SerializeField] private ToolData[] toolCatalog;
        [SerializeField] private ToolData bareHandsTool;
        [SerializeField] private ToolData snowShovelTool;
        [SerializeField] private ToolData snowBlowerTool;
        [SerializeField] private UpgradeConfig config;

        [Header("Player References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private SnowClearerAgent playerClearer;
        [SerializeField] private SnowContainer playerSnowContainer;
        [SerializeField] private PlayerToolVisual playerToolVisual;
        [SerializeField] private FPPViewmodelController fppViewmodel;
        [SerializeField] private PlayerTemperature playerTemperature;

        [Header("Automation, Vehicles & Heat Beacons")]
        [SerializeField] private RobotSpawner robotSpawner;
        [SerializeField] private SnowPlowTruck snowPlowTruck;
        [SerializeField] private HeatBeacon heatBeaconPrefab;
        [SerializeField] private HUDController hudController;
        [SerializeField] private int truckUnlockCost = 260;
        [SerializeField] private int maxHeatBeacons = 3;
        [SerializeField] private int[] heatBeaconCosts = { 40, 160, 550 };

        public const double BasePricePerSnowball = 0.10;

        private readonly HashSet<string> unlockedToolIds = new HashSet<string>();
        private readonly List<HeatBeacon> placedBeacons = new List<HeatBeacon>();

        public double Money { get; private set; }
        public int Coins => Mathf.FloorToInt((float)(Money + 0.0001));
        public int CurrentToolIndex { get; private set; }
        public ToolData CurrentTool { get; private set; }
        public ToolData SnowShovelTool => GetTool(1) ?? snowShovelTool;
        public ToolData SnowBlowerTool => GetTool(3) ?? snowBlowerTool;
        public bool IsShovelUnlocked => IsToolUnlocked("snow_shovel");
        public bool IsBlowerUnlocked => IsToolUnlocked("snow_blower");
        public bool IsTruckUnlocked { get; private set; }
        public int TruckUnlockCost => truckUnlockCost;
        public RobotSpawner RobotSpawner => robotSpawner;
        public SnowPlowTruck SnowPlowTruck => snowPlowTruck;
        public SnowContainer PlayerSnowContainer => playerSnowContainer;

        public int DigPowerLevel { get; private set; }
        public int RadiusLevel { get; private set; }
        public int CapacityLevel { get; private set; }
        public int SpeedLevel { get; private set; }
        public int ThermalSuitLevel { get; private set; }

        public int HeatBeaconsPurchased { get; private set; }
        public int HeatBeaconsPlaced => placedBeacons.Count;
        public int HeatBeaconsAvailable => Mathf.Max(0, HeatBeaconsPurchased - HeatBeaconsPlaced);
        public int MaxHeatBeacons => maxHeatBeacons;

        public event Action<int> OnCoinsChanged;
        public event Action<double> OnMoneyChanged;
        public event Action OnUpgradesChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            BuildToolCatalogFallback();

            unlockedToolIds.Clear();
            ToolData first = GetTool(0);
            if (first != null)
            {
                unlockedToolIds.Add(first.toolId);
                CurrentToolIndex = 0;
                CurrentTool = first;
            }
            else
            {
                unlockedToolIds.Add("bare_hands");
                CurrentToolIndex = 0;
                CurrentTool = bareHandsTool;
            }
        }

        private void Start()
        {
            if (hudController == null)
                hudController = FindFirstObjectByType<HUDController>();

            ApplyStatsToPlayer();
            NotifyMoneyChanged();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsGameplayInputLocked)
                return;

            Keyboard kb = Keyboard.current;
            if (kb == null)
                return;

            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) TrySwitchToolByHotkey(0);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) TrySwitchToolByHotkey(1);
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) TrySwitchToolByHotkey(2);
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) TrySwitchToolByHotkey(3);
            else if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) TrySwitchToolByHotkey(4);

            if (kb.fKey.wasPressedThisFrame)
                TryPlaceHeatBeacon();

            if (Mouse.current != null)
            {
                float scrollY = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.5f)
                    CycleUnlockedTool(scrollY > 0f ? -1 : 1);
            }
        }

        private void CycleUnlockedTool(int step)
        {
            int count = GetToolCount();
            if (count <= 1) return;

            for (int offset = 1; offset < count; offset++)
            {
                int candidate = (CurrentToolIndex + step * offset + count * 4) % count;
                if (IsToolUnlocked(candidate))
                {
                    EquipTool(candidate);
                    return;
                }
            }
        }

        private void TrySwitchToolByHotkey(int index)
        {
            if (index < 0 || index >= GetToolCount())
                return;

            if (IsToolUnlocked(index))
                EquipTool(index);
        }

        private void BuildToolCatalogFallback()
        {
            if (toolCatalog != null && toolCatalog.Length > 0)
                return;

            var list = new List<ToolData>();
            if (bareHandsTool != null) list.Add(bareHandsTool);
            if (snowShovelTool != null) list.Add(snowShovelTool);
            if (snowBlowerTool != null) list.Add(snowBlowerTool);
            toolCatalog = list.ToArray();
        }

        public int GetToolCount() => toolCatalog != null ? toolCatalog.Length : 0;

        public ToolData GetTool(int index)
        {
            if (toolCatalog == null || index < 0 || index >= toolCatalog.Length)
                return null;
            return toolCatalog[index];
        }

        public bool IsToolUnlocked(int index)
        {
            ToolData tool = GetTool(index);
            return tool != null && IsToolUnlocked(tool.toolId);
        }

        public bool IsToolUnlocked(string toolId)
        {
            return !string.IsNullOrEmpty(toolId) && unlockedToolIds.Contains(toolId);
        }

        public bool IsToolEquipped(int index)
        {
            ToolData tool = GetTool(index);
            return tool != null && CurrentTool == tool;
        }

        public bool IsToolPrereqMet(int index)
        {
            return index <= 0 || IsToolUnlocked(index - 1);
        }

        public static string FormatMoney(double amount)
        {
            double rounded = Math.Round(Math.Max(0.0, amount), 1, MidpointRounding.AwayFromZero);
            double frac = Math.Abs(rounded - Math.Round(rounded));
            if (frac < 0.05)
                return "$" + Math.Round(rounded).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            return "$" + rounded.ToString("N1", System.Globalization.CultureInfo.InvariantCulture);
        }

        public bool CanAfford(double cost) => Money + 0.0001 >= cost;

        public double EstimateBagSellMoney()
        {
            if (playerSnowContainer == null || playerSnowContainer.IsEmpty)
                return 0.0;

            return Math.Round(playerSnowContainer.CurrentSnow * BasePricePerSnowball, 1, MidpointRounding.AwayFromZero);
        }

        public int EstimateBagSellCoins() => Mathf.FloorToInt((float)(EstimateBagSellMoney() + 0.0001));

        public double SellAllPlayerSnow()
        {
            if (playerSnowContainer == null || playerSnowContainer.IsEmpty)
                return 0.0;

            float withdrawn = playerSnowContainer.WithdrawSnowWithValue(playerSnowContainer.CurrentSnow, out float weightedValue);
            if (withdrawn <= 0f)
                return 0.0;

            double earned = Math.Round(weightedValue * BasePricePerSnowball, 1, MidpointRounding.AwayFromZero);
            if (earned < 0.1 && withdrawn >= 0.5f)
                earned = 0.1;

            if (earned > 0.0)
            {
                AddMoney(earned);
                AudioManager.Instance?.PlayCoinDeposit();
            }

            return earned;
        }

        public void AddMoney(double amount)
        {
            if (amount <= 0.0001)
                return;

            Money = Math.Round(Money + amount, 2, MidpointRounding.AwayFromZero);
            NotifyMoneyChanged();
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0)
                return;
            AddMoney(amount);
        }

        public bool TrySpendMoney(double amount)
        {
            if (amount < 0.0 || !CanAfford(amount))
                return false;

            if (amount > 0.0)
            {
                Money = Math.Max(0.0, Math.Round(Money - amount, 2, MidpointRounding.AwayFromZero));
                NotifyMoneyChanged();
            }
            return true;
        }

        public bool TrySpendCoins(int amount) => TrySpendMoney(amount);

        private void NotifyMoneyChanged()
        {
            OnMoneyChanged?.Invoke(Money);
            OnCoinsChanged?.Invoke(Coins);
            OnUpgradesChanged?.Invoke();
        }

        public bool TryBuyOrEquipTool(int index) => TryBuyOrEquipTool(index, out _);

        public bool TryBuyOrEquipTool(int index, out ShopActionResult result)
        {
            ToolData tool = GetTool(index);
            if (tool == null)
            {
                result = ShopActionResult.Unavailable;
                return false;
            }

            if (IsToolUnlocked(tool.toolId))
            {
                bool equipped = EquipTool(index);
                result = equipped ? ShopActionResult.Equipped : ShopActionResult.Unavailable;
                return equipped;
            }

            if (!IsToolPrereqMet(index))
            {
                result = ShopActionResult.LockedPrerequisite;
                return false;
            }

            if (!CanAfford(tool.unlockCost))
            {
                result = ShopActionResult.InsufficientCoins;
                return false;
            }

            Money = Math.Max(0.0, Math.Round(Money - tool.unlockCost, 2, MidpointRounding.AwayFromZero));
            unlockedToolIds.Add(tool.toolId);
            CurrentToolIndex = index;
            CurrentTool = tool;

            ApplyStatsToPlayer();
            AudioManager.Instance?.PlayUpgradeBuy();
            FeedbackManager.Instance?.PlayToolUnlockFeedback();
            NotifyMoneyChanged();
            result = ShopActionResult.Success;
            return true;
        }

        public bool EquipTool(int index)
        {
            ToolData tool = GetTool(index);
            if (tool == null || !IsToolUnlocked(tool.toolId))
                return false;

            if (CurrentTool == tool && CurrentToolIndex == index)
                return true;

            CurrentToolIndex = index;
            CurrentTool = tool;

            ApplyStatsToPlayer();
            AudioManager.Instance?.PlayUpgradeBuy();
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryUnlockShovel() => TryBuyOrEquipTool(FindToolIndex("snow_shovel", 1));
        public bool TryUnlockBlower() => TryBuyOrEquipTool(FindToolIndex("snow_blower", 3));

        private int FindToolIndex(string toolId, int fallbackIndex)
        {
            int count = GetToolCount();
            for (int i = 0; i < count; i++)
            {
                ToolData t = GetTool(i);
                if (t != null && t.toolId == toolId)
                    return i;
            }
            return fallbackIndex;
        }

        public bool TryBuyRobot() => TryBuyRobot(out _);

        public bool TryBuyRobot(out ShopActionResult result)
        {
            if (robotSpawner == null)
            {
                result = ShopActionResult.Unavailable;
                return false;
            }

            if (robotSpawner.RobotCount >= robotSpawner.MaxRobots)
            {
                result = ShopActionResult.MaxLevel;
                return false;
            }

            int cost = robotSpawner.GetNextRobotCost();
            if (!CanAfford(cost))
            {
                result = ShopActionResult.InsufficientCoins;
                return false;
            }

            if (robotSpawner.SpawnOneRobot() == null)
            {
                result = ShopActionResult.Unavailable;
                return false;
            }

            Money = Math.Max(0.0, Math.Round(Money - cost, 2, MidpointRounding.AwayFromZero));
            AudioManager.Instance?.PlayUpgradeBuy();
            FeedbackManager.Instance?.PlayToolUnlockFeedback();
            NotifyMoneyChanged();
            result = ShopActionResult.Success;
            return true;
        }

        public bool TryUpgradeRobotSpeed() => TryUpgradeRobotSpeed(out _);

        public bool TryUpgradeRobotSpeed(out ShopActionResult result)
        {
            if (robotSpawner == null)
            {
                result = ShopActionResult.Unavailable;
                return false;
            }

            if (robotSpawner.RobotCount <= 0)
            {
                result = ShopActionResult.LockedPrerequisite;
                return false;
            }

            if (robotSpawner.RobotSpeedLevel >= robotSpawner.MaxSpeedLevel)
            {
                result = ShopActionResult.MaxLevel;
                return false;
            }

            int cost = robotSpawner.GetNextSpeedCost();
            if (!CanAfford(cost))
            {
                result = ShopActionResult.InsufficientCoins;
                return false;
            }

            Money = Math.Max(0.0, Math.Round(Money - cost, 2, MidpointRounding.AwayFromZero));
            robotSpawner.IncrementUpgradeLevel();
            AudioManager.Instance?.PlayUpgradeBuy();
            NotifyMoneyChanged();
            result = ShopActionResult.Success;
            return true;
        }

        public int GetNextHeatBeaconCost()
        {
            if (HeatBeaconsPurchased >= maxHeatBeacons)
                return 0;

            if (heatBeaconCosts != null && HeatBeaconsPurchased < heatBeaconCosts.Length)
                return heatBeaconCosts[HeatBeaconsPurchased];

            return 200 + HeatBeaconsPurchased * 220;
        }

        public bool TryBuyHeatBeacon() => TryBuyHeatBeacon(out _);

        public bool TryBuyHeatBeacon(out ShopActionResult result)
        {
            if (HeatBeaconsPurchased >= maxHeatBeacons)
            {
                result = ShopActionResult.MaxLevel;
                return false;
            }

            int cost = GetNextHeatBeaconCost();
            if (!CanAfford(cost))
            {
                result = ShopActionResult.InsufficientCoins;
                return false;
            }

            Money = Math.Max(0.0, Math.Round(Money - cost, 2, MidpointRounding.AwayFromZero));
            HeatBeaconsPurchased++;
            AudioManager.Instance?.PlayUpgradeBuy();
            FeedbackManager.Instance?.PlayToolUnlockFeedback();
            NotifyMoneyChanged();
            result = ShopActionResult.Success;
            return true;
        }

        public bool TryPlaceHeatBeacon()
        {
            if (HeatBeaconsAvailable <= 0 || heatBeaconPrefab == null || playerController == null)
                return false;

            if (snowPlowTruck != null && snowPlowTruck.IsPlayerDriving)
            {
                hudController?.ShowEventBanner("Hãy xuống Xe ủi trước khi đặt Cột sưởi!", 2.5f);
                return false;
            }

            Vector3 pPos = playerController.transform.position;
            Vector3 forward = playerController.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();

            Vector3 spawnPos = pPos + forward * 1.8f;
            SnowGridManager grid = SnowGridManager.Instance;
            if (grid != null)
            {
                if (grid.IsPointInsideIndoorExclusion(pPos, 0.25f) || grid.IsPointInsideIndoorExclusion(spawnPos, 0.45f))
                {
                    hudController?.ShowEventBanner("Chỉ có thể đặt Cột sưởi ngoài bãi tuyết!", 2.5f);
                    return false;
                }

                spawnPos = grid.ClampToPlayableBounds(spawnPos, 2.0f);
                spawnPos.y = Mathf.Max(0f, grid.GetSupportYAtWorldPos(spawnPos, 0.12f));
            }
            else
            {
                spawnPos.y = 0f;
            }

            HeatBeacon beacon = Instantiate(heatBeaconPrefab, spawnPos, Quaternion.identity);
            beacon.name = $"HeatBeacon_{placedBeacons.Count + 1}";
            placedBeacons.Add(beacon);

            Physics.SyncTransforms();
            if (playerTemperature == null)
                playerTemperature = playerController.GetComponent<PlayerTemperature>();
            playerTemperature?.RefreshWarmZoneOverlap();

            AudioManager.Instance?.PlayUpgradeBuy();
            FeedbackManager.Instance?.PlayCameraShake(0.015f, 0.18f);
            hudController?.ShowEventBanner($"Đã đặt Cột sưởi di động! (Còn sẵn: {HeatBeaconsAvailable})", 3.0f);
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryUnlockTruck() => TryUnlockTruck(out _);

        public bool TryUnlockTruck(out ShopActionResult result)
        {
            if (snowPlowTruck == null)
            {
                result = ShopActionResult.Unavailable;
                return false;
            }

            if (IsTruckUnlocked)
            {
                result = ShopActionResult.MaxLevel;
                return false;
            }

            if (!CanAfford(truckUnlockCost))
            {
                result = ShopActionResult.InsufficientCoins;
                return false;
            }

            Money = Math.Max(0.0, Math.Round(Money - truckUnlockCost, 2, MidpointRounding.AwayFromZero));
            IsTruckUnlocked = true;
            snowPlowTruck.UnlockAndActivate();
            AudioManager.Instance?.PlayUpgradeBuy();
            FeedbackManager.Instance?.PlayToolUnlockFeedback();
            NotifyMoneyChanged();
            result = ShopActionResult.Success;
            return true;
        }

        public bool TryUpgradeStat(StatUpgradeType type) => TryUpgradeStat(type, out _);

        public bool TryUpgradeStat(StatUpgradeType type, out ShopActionResult result)
        {
            StatUpgradeSpec spec = GetSpec(type);
            int level = GetStatLevel(type);
            if (level >= spec.maxLevel)
            {
                result = ShopActionResult.MaxLevel;
                return false;
            }

            int cost = spec.GetCostForLevel(level);
            if (!CanAfford(cost))
            {
                result = ShopActionResult.InsufficientCoins;
                return false;
            }

            Money = Math.Max(0.0, Math.Round(Money - cost, 2, MidpointRounding.AwayFromZero));
            switch (type)
            {
                case StatUpgradeType.DigPower:
                    DigPowerLevel++;
                    break;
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
            NotifyMoneyChanged();
            result = ShopActionResult.Success;
            return true;
        }

        public int GetStatLevel(StatUpgradeType type)
        {
            switch (type)
            {
                case StatUpgradeType.DigPower: return DigPowerLevel;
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
                case StatUpgradeType.DigPower: return config.digPowerSpec;
                case StatUpgradeType.ClearingRadius: return config.radiusSpec;
                case StatUpgradeType.BagCapacity: return config.capacitySpec;
                case StatUpgradeType.MoveSpeed: return config.speedSpec;
                case StatUpgradeType.ThermalSuit: return config.thermalSuitSpec;
                default: return default;
            }
        }

        public float GetDigPowerMultiplier()
        {
            float pctPerLevel = config != null ? config.digPowerSpec.bonusPerLevel * 0.01f : 0.15f;
            return 1f + DigPowerLevel * pctPerLevel;
        }

        public float GetRadiusMultiplier()
        {
            float pctPerLevel = config != null ? config.radiusSpec.bonusPerLevel * 0.01f : 0.10f;
            return 1f + RadiusLevel * pctPerLevel;
        }

        public float GetCurrentClearingRadius()
        {
            float baseRadius = CurrentTool != null ? CurrentTool.baseRadius : 0.75f;
            return baseRadius * GetRadiusMultiplier();
        }

        public float GetCurrentClearPower()
        {
            float basePower = CurrentTool != null ? CurrentTool.baseClearSpeed : 0.65f;
            return basePower * GetDigPowerMultiplier();
        }

        public float GetCurrentReachDistance()
        {
            return CurrentTool != null ? CurrentTool.reachDistance : 2.8f;
        }

        public float GetCurrentBagCapacity()
        {
            float baseCap = config != null ? config.baseBagCapacity : 20f;
            if (config != null)
                return config.capacitySpec.GetCustomValueOrFallback(CapacityLevel, baseCap);
            return baseCap;
        }

        public float GetCurrentMoveSpeed()
        {
            float baseSpeed = config != null ? config.baseMoveSpeed : 7.0f;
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
                ToolData tool = CurrentTool;
                bool isCone = tool != null && tool.clearingShape == "Cone";
                float reach = tool != null ? tool.reachDistance : 2.8f;
                float falloff = tool != null ? tool.falloffExponent : 2.4f;
                float flyInterval = tool != null ? tool.flyEffectInterval : 0.22f;
                int burstCount = tool != null ? tool.burstParticleCount : 2;
                string toolId = tool != null ? tool.toolId : "bare_hands";

                playerClearer.SetToolProfile(
                    GetCurrentClearingRadius(),
                    GetCurrentClearPower(),
                    reach,
                    isCone,
                    falloff,
                    flyInterval,
                    burstCount,
                    toolId);
            }

            if (playerSnowContainer != null)
                playerSnowContainer.SetMaxCapacity(GetCurrentBagCapacity());

            if (playerToolVisual != null && CurrentTool != null)
                playerToolVisual.SetTool(CurrentTool.toolId);

            if (fppViewmodel != null && CurrentTool != null)
                fppViewmodel.SetTool(CurrentTool.toolId);

            if (playerTemperature == null && playerController != null)
                playerTemperature = playerController.GetComponent<PlayerTemperature>();

            if (playerTemperature != null)
                playerTemperature.SetColdDrainMultiplier(GetColdDrainMultiplier());
        }
    }
}
