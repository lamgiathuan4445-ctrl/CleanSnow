using System;

namespace CleanSnow.Upgrades
{
    public enum StatUpgradeType
    {
        DigPower,
        ClearingRadius,
        BagCapacity,
        MoveSpeed,
        ThermalSuit
    }

    [Serializable]
    public struct StatUpgradeSpec
    {
        public StatUpgradeType type;
        public string displayNameVi;
        public string unitSuffix;
        public int maxLevel;
        public int baseCost;
        public int costIncreasePerLevel;
        public float bonusPerLevel;

        public int GetCostForLevel(int currentLevel)
        {
            if (currentLevel >= maxLevel)
                return 0;

            return baseCost + currentLevel * costIncreasePerLevel;
        }
    }
}
