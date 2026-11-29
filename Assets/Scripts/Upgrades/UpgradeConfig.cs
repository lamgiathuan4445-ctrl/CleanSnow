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
            maxLevel = 8,
            baseCost = 20,
            costIncreasePerLevel = 18,
            bonusPerLevel = 0.35f
        };

        public StatUpgradeSpec capacitySpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.BagCapacity,
            displayNameVi = "Sức chứa túi",
            unitSuffix = "",
            maxLevel = 8,
            baseCost = 15,
            costIncreasePerLevel = 16,
            bonusPerLevel = 15f
        };

        public StatUpgradeSpec speedSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.MoveSpeed,
            displayNameVi = "Tốc độ chạy",
            unitSuffix = "m/s",
            maxLevel = 8,
            baseCost = 20,
            costIncreasePerLevel = 16,
            bonusPerLevel = 0.75f
        };

        public StatUpgradeSpec thermalSuitSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.ThermalSuit,
            displayNameVi = "Áo giữ nhiệt",
            unitSuffix = "% giảm lạnh",
            maxLevel = 8,
            baseCost = 22,
            costIncreasePerLevel = 18,
            bonusPerLevel = 13f
        };
    }
}
