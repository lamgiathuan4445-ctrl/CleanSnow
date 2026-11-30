using UnityEngine;

namespace CleanSnow.Upgrades
{
    /// <summary>
    /// ScriptableObject holding base player stats and upgrade scaling curves.
    /// </summary>
    [CreateAssetMenu(fileName = "UpgradeConfig", menuName = "CleanSnow/Upgrade Config")]
    public class UpgradeConfig : ScriptableObject
    {
        public float baseBagCapacity = 28f;
        public float baseMoveSpeed = 7.0f;

        public StatUpgradeSpec digPowerSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.DigPower,
            displayNameVi = "Lực & Tốc độ đào",
            unitSuffix = "%",
            maxLevel = 8,
            baseCost = 25,
            costIncreasePerLevel = 30,
            bonusPerLevel = 15f
        };

        public StatUpgradeSpec radiusSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.ClearingRadius,
            displayNameVi = "Phạm vi phụ trợ",
            unitSuffix = "%",
            maxLevel = 8,
            baseCost = 30,
            costIncreasePerLevel = 35,
            bonusPerLevel = 10f
        };

        public StatUpgradeSpec capacitySpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.BagCapacity,
            displayNameVi = "Sức chứa túi",
            unitSuffix = "",
            maxLevel = 8,
            baseCost = 15,
            costIncreasePerLevel = 22,
            bonusPerLevel = 36f
        };

        public StatUpgradeSpec speedSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.MoveSpeed,
            displayNameVi = "Tốc độ chạy",
            unitSuffix = "m/s",
            maxLevel = 8,
            baseCost = 20,
            costIncreasePerLevel = 24,
            bonusPerLevel = 1.0f
        };

        public StatUpgradeSpec thermalSuitSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.ThermalSuit,
            displayNameVi = "Áo giữ nhiệt",
            unitSuffix = "% giảm lạnh",
            maxLevel = 8,
            baseCost = 22,
            costIncreasePerLevel = 24,
            bonusPerLevel = 16f
        };
    }
}
