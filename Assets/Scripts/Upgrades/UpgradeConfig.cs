using UnityEngine;

namespace CleanSnow.Upgrades
{
    /// <summary>
    /// ScriptableObject holding base player stats and upgrade scaling curves.
    /// </summary>
    [CreateAssetMenu(fileName = "UpgradeConfig", menuName = "CleanSnow/Upgrade Config")]
    public class UpgradeConfig : ScriptableObject
    {
        public float baseBagCapacity = 22f;
        public float baseMoveSpeed = 6.5f;

        public StatUpgradeSpec radiusSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.ClearingRadius,
            displayNameVi = "Phạm vi xúc",
            unitSuffix = "m",
            maxLevel = 10,
            baseCost = 20,
            costIncreasePerLevel = 22,
            bonusPerLevel = 0.40f
        };

        public StatUpgradeSpec capacitySpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.BagCapacity,
            displayNameVi = "Sức chứa túi",
            unitSuffix = "",
            maxLevel = 10,
            baseCost = 15,
            costIncreasePerLevel = 20,
            bonusPerLevel = 18f
        };

        public StatUpgradeSpec speedSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.MoveSpeed,
            displayNameVi = "Tốc độ chạy",
            unitSuffix = "m/s",
            maxLevel = 10,
            baseCost = 20,
            costIncreasePerLevel = 20,
            bonusPerLevel = 0.70f
        };

        public StatUpgradeSpec thermalSuitSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.ThermalSuit,
            displayNameVi = "Áo giữ nhiệt",
            unitSuffix = "% giảm lạnh",
            maxLevel = 10,
            baseCost = 22,
            costIncreasePerLevel = 22,
            bonusPerLevel = 12f
        };
    }
}
