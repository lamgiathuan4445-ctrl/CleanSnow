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
        public int[] levelCosts;
        public float[] levelValues;

        public int GetCostForLevel(int currentLevel)
        {
            if (currentLevel >= maxLevel)
                return 0;

            if (levelCosts != null && currentLevel >= 0 && currentLevel < levelCosts.Length)
                return levelCosts[currentLevel];

            return baseCost + currentLevel * costIncreasePerLevel;
        }

        public float GetCustomValueOrFallback(int level, float baseValue)
        {
            if (levelValues != null && levelValues.Length > 0)
            {
                int idx = Math.Max(0, Math.Min(level, levelValues.Length - 1));
                return levelValues[idx];
            }
            return baseValue + level * bonusPerLevel;
        }
    }
}
