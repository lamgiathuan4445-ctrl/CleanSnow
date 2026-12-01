using UnityEngine;

namespace CleanSnow.Upgrades
{
    /// <summary>
    /// ScriptableObject holding base player stats and steep Ice Planet upgrade progression curves.
    /// </summary>
    [CreateAssetMenu(fileName = "UpgradeConfig", menuName = "CleanSnow/Upgrade Config")]
    public class UpgradeConfig : ScriptableObject
    {
        public float baseBagCapacity = 20f;
        public float baseMoveSpeed = 7.2f;

        public StatUpgradeSpec digPowerSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.DigPower,
            displayNameVi = "Lực & Tốc độ đào",
            unitSuffix = "%",
            maxLevel = 8,
            baseCost = 3,
            costIncreasePerLevel = 25,
            bonusPerLevel = 25f,
            levelCosts = new[] { 3, 9, 25, 68, 180, 460, 1200, 3000 }
        };

        public StatUpgradeSpec radiusSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.ClearingRadius,
            displayNameVi = "Phạm vi phụ trợ",
            unitSuffix = "%",
            maxLevel = 8,
            baseCost = 4,
            costIncreasePerLevel = 30,
            bonusPerLevel = 12f,
            levelCosts = new[] { 4, 12, 32, 85, 220, 560, 1450, 3600 }
        };

        public StatUpgradeSpec capacitySpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.BagCapacity,
            displayNameVi = "Sức chứa túi",
            unitSuffix = "",
            maxLevel = 8,
            baseCost = 2,
            costIncreasePerLevel = 20,
            bonusPerLevel = 40f,
            levelCosts = new[] { 2, 6, 16, 42, 110, 280, 720, 1800 },
            levelValues = new[] { 20f, 45f, 95f, 190f, 380f, 780f, 1600f, 3400f, 7000f }
        };

        public StatUpgradeSpec speedSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.MoveSpeed,
            displayNameVi = "Tốc độ chạy",
            unitSuffix = "m/s",
            maxLevel = 8,
            baseCost = 3,
            costIncreasePerLevel = 22,
            bonusPerLevel = 1.1f,
            levelCosts = new[] { 3, 10, 28, 75, 195, 500, 1300, 3200 }
        };

        public StatUpgradeSpec thermalSuitSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.ThermalSuit,
            displayNameVi = "Áo giữ nhiệt",
            unitSuffix = "% giảm lạnh",
            maxLevel = 8,
            baseCost = 4,
            costIncreasePerLevel = 24,
            bonusPerLevel = 18f,
            levelCosts = new[] { 4, 11, 30, 80, 210, 540, 1400, 3500 }
        };
    }
}
