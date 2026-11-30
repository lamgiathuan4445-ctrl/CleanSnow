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

        public StatUpgradeSpec radiusSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.ClearingRadius,
            displayNameVi = "Phạm vi phụ trợ",
            unitSuffix = "%",
            maxLevel = 10,
            baseCost = 30,
            costIncreasePerLevel = 35,
            bonusPerLevel = 8f
        };

        public StatUpgradeSpec capacitySpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.BagCapacity,
            displayNameVi = "Sức chứa túi",
            unitSuffix = "",
            maxLevel = 12,
            baseCost = 15,
            costIncreasePerLevel = 20,
            bonusPerLevel = 24f
        };

        public StatUpgradeSpec speedSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.MoveSpeed,
            displayNameVi = "Tốc độ chạy",
            unitSuffix = "m/s",
            maxLevel = 12,
            baseCost = 20,
            costIncreasePerLevel = 22,
            bonusPerLevel = 0.75f
        };

        public StatUpgradeSpec thermalSuitSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.ThermalSuit,
            displayNameVi = "Áo giữ nhiệt",
            unitSuffix = "% giảm lạnh",
            maxLevel = 12,
            baseCost = 22,
            costIncreasePerLevel = 22,
            bonusPerLevel = 13f
        };
    }
}
