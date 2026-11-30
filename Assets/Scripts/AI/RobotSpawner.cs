using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CleanSnow.AI
{
    /// <summary>
    /// Spawns and upgrades autonomous SnowRobots on the baked NavMesh.
    /// </summary>
    public class RobotSpawner : MonoBehaviour
    {
        public static RobotSpawner Instance { get; private set; }

        [Header("Prefab & Locations")]
        [SerializeField] private SnowRobotAI robotPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform meltingStationTarget;

        [Header("Economy & Limits")]
        [SerializeField] private int maxRobots = 5;
        [SerializeField] private int robotBaseCost = 100;
        [SerializeField] private int robotCostStep = 70;
        [SerializeField] private int maxSpeedLevel = 4;
        [SerializeField] private int speedBaseCost = 80;
        [SerializeField] private int speedCostStep = 60;

        [Header("Robot Stats")]
        [SerializeField] private float baseRobotSpeed = 5.0f;
        [SerializeField] private float speedBonusPerLevel = 1.2f;
        [SerializeField] private float baseRobotPower = 3.2f;
        [SerializeField] private float powerBonusPerLevel = 1.5f;
        [SerializeField] private float robotClearRadius = 1.6f;
        [SerializeField] private float robotBagCapacity = 35f;

        private readonly List<SnowRobotAI> spawnedRobots = new List<SnowRobotAI>();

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
            return RobotCount >= maxRobots ? 0 : robotBaseCost + RobotCount * robotCostStep;
        }

        public int GetNextSpeedCost()
        {
            return RobotSpeedLevel >= maxSpeedLevel ? 0 : speedBaseCost + RobotSpeedLevel * speedCostStep;
        }

        public float GetCurrentRobotSpeed() => baseRobotSpeed + RobotSpeedLevel * speedBonusPerLevel;
        public float GetCurrentRobotPower() => baseRobotPower + RobotSpeedLevel * powerBonusPerLevel;

        public SnowRobotAI SpawnOneRobot()
        {
            if (robotPrefab == null || RobotCount >= maxRobots)
                return null;

            int index = spawnedRobots.Count;
            Vector3 desiredPos = spawnPoint != null ? spawnPoint.position : new Vector3(2.6f, 0f, -1.8f);
            desiredPos += new Vector3((index % 2 == 0 ? -1f : 1f) * 0.9f * ((index / 2) + 1), 0f, (index / 2) * 1.1f);

            if (NavMesh.SamplePosition(desiredPos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                desiredPos = hit.position;

            SnowRobotAI robot = Instantiate(robotPrefab, desiredPos, Quaternion.identity, transform);
            robot.name = $"SnowRobot_{index + 1}";
            robot.Initialize(
                meltingStationTarget,
                index,
                GetCurrentRobotSpeed(),
                GetCurrentRobotPower(),
                robotClearRadius,
                robotBagCapacity);

            spawnedRobots.Add(robot);
            return robot;
        }

        public void IncrementSpeedLevel()
        {
            if (RobotSpeedLevel >= maxSpeedLevel)
                return;

            RobotSpeedLevel++;
            float spd = GetCurrentRobotSpeed();
            float pwr = GetCurrentRobotPower();

            for (int i = 0; i < spawnedRobots.Count; i++)
            {
                if (spawnedRobots[i] != null)
                    spawnedRobots[i].UpdateUpgradedStats(spd, pwr);
            }
        }
    }
}
