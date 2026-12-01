using System.Collections.Generic;
using CleanSnow.Snow;
using UnityEngine;

namespace CleanSnow.AI
{
    /// <summary>
    /// Spawns and upgrades lightweight autonomous SnowBots outside the warehouse front entrance.
    /// </summary>
    public class RobotSpawner : MonoBehaviour
    {
        public static RobotSpawner Instance { get; private set; }

        [Header("Prefab & Locations")]
        [SerializeField] private SnowRobotAI robotPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform meltingStationTarget;

        [Header("Economy & Limits (Tab 3 Automation)")]
        [SerializeField] private int maxRobots = 5;
        [SerializeField] private int[] robotCosts = { 180, 520, 1400, 3500, 8500 };
        [SerializeField] private int maxSpeedLevel = 5;
        [SerializeField] private int[] upgradeCosts = { 220, 650, 1800, 4500, 11000 };

        [Header("Robot Stats & Upgrade Scaling")]
        [SerializeField] private float baseRobotSpeed = 5.6f;
        [SerializeField] private float speedBonusPerLevel = 1.4f;
        [SerializeField] private float baseRobotPower = 6.0f;
        [SerializeField] private float powerBonusPerLevel = 4.0f;
        [SerializeField] private float robotClearRadius = 1.85f;
        [SerializeField] private float radiusBonusPerLevel = 0.45f;
        [SerializeField] private float robotBagCapacity = 60f;
        [SerializeField] private float bagBonusPerLevel = 80f;
        [SerializeField] private float coinMultiplierPerLevel = 0.35f;

        private readonly List<SnowRobotAI> spawnedRobots = new List<SnowRobotAI>();
        private static readonly float[] SpawnOffsetsX = { -2.8f, -1.4f, 0f, 1.4f, 2.8f };

        public int RobotCount => spawnedRobots.Count;
        public int MaxRobots => maxRobots;
        public int RobotSpeedLevel { get; private set; }
        public int MaxSpeedLevel => maxSpeedLevel;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public int GetNextRobotCost()
        {
            if (RobotCount >= maxRobots)
                return 0;

            if (robotCosts != null && RobotCount < robotCosts.Length)
                return robotCosts[RobotCount];

            return 300 + RobotCount * 450;
        }

        public int GetNextSpeedCost()
        {
            if (RobotSpeedLevel >= maxSpeedLevel)
                return 0;

            if (upgradeCosts != null && RobotSpeedLevel < upgradeCosts.Length)
                return upgradeCosts[RobotSpeedLevel];

            return 250 + RobotSpeedLevel * 300;
        }

        public float GetCurrentRobotSpeed() => baseRobotSpeed + RobotSpeedLevel * speedBonusPerLevel;
        public float GetCurrentRobotPower() => baseRobotPower + RobotSpeedLevel * powerBonusPerLevel;
        public float GetCurrentRobotRadius() => robotClearRadius + RobotSpeedLevel * radiusBonusPerLevel;
        public float GetCurrentRobotCapacity() => robotBagCapacity + RobotSpeedLevel * bagBonusPerLevel;
        public float GetCurrentCoinMultiplier() => 1.0f + RobotSpeedLevel * coinMultiplierPerLevel;

        public SnowRobotAI SpawnOneRobot()
        {
            if (robotPrefab == null || RobotCount >= maxRobots)
                return null;

            int index = spawnedRobots.Count;
            Vector3 anchor = spawnPoint != null ? spawnPoint.position : new Vector3(0f, 0f, 4.2f);
            float offsetX = SpawnOffsetsX[index % SpawnOffsetsX.Length];
            Vector3 desiredPos = new Vector3(anchor.x + offsetX, 0f, Mathf.Max(4.0f, anchor.z));

            if (SnowGridManager.Instance != null)
            {
                desiredPos = SnowGridManager.Instance.ResolveOutOfIndoorExclusion(desiredPos, 0.9f);
                desiredPos.y = Mathf.Max(0f, SnowGridManager.Instance.GetSupportYAtWorldPos(desiredPos, 0.24f));
            }

            SnowRobotAI robot = Instantiate(robotPrefab, desiredPos, Quaternion.identity, transform);
            robot.name = $"SnowRobot_{index + 1}";
            robot.Initialize(
                meltingStationTarget,
                index,
                GetCurrentRobotSpeed(),
                GetCurrentRobotPower(),
                GetCurrentRobotRadius(),
                GetCurrentRobotCapacity(),
                GetCurrentCoinMultiplier());

            spawnedRobots.Add(robot);
            return robot;
        }

        public void IncrementUpgradeLevel()
        {
            if (RobotSpeedLevel >= maxSpeedLevel)
                return;

            RobotSpeedLevel++;
            float spd = GetCurrentRobotSpeed();
            float pwr = GetCurrentRobotPower();
            float rad = GetCurrentRobotRadius();
            float cap = GetCurrentRobotCapacity();
            float mult = GetCurrentCoinMultiplier();

            for (int i = 0; i < spawnedRobots.Count; i++)
            {
                if (spawnedRobots[i] != null)
                    spawnedRobots[i].UpdateUpgradedStats(spd, pwr, rad, cap, mult);
            }
        }

        public void IncrementSpeedLevel() => IncrementUpgradeLevel();
    }
}
