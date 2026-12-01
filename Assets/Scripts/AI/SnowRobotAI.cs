using UnityEngine;
using UnityEngine.AI;
using CleanSnow.Audio;
using CleanSnow.Core;
using CleanSnow.Snow;
using CleanSnow.Upgrades;

namespace CleanSnow.AI
{
    /// <summary>
    /// Lightweight autonomous snow-clearing SnowBot using Transform steering + SnowClearerAgent + SnowContainer.
    /// Does not require NavMesh baking, rides snow hills smoothly, skirts around IndoorExclusionBounds,
    /// and deposits full loads in front of the warehouse into Coins with flying snow chunks.
    /// </summary>
    [RequireComponent(typeof(SnowContainer), typeof(SnowClearerAgent))]
    public class SnowRobotAI : MonoBehaviour
    {
        public enum RobotState
        {
            SeekingSnow,
            ClearingSnow,
            ReturningToBase,
            Depositing,
            Idle
        }

        [SerializeField] private Transform visualsRoot;
        [SerializeField] private float searchInterval = 0.55f;
        [SerializeField] private float depositDistance = 1.6f;
        [SerializeField] private float depositDrainRate = 32f;
        [SerializeField] private float coinsPerSnowUnit = 0.1f;
        [SerializeField] private float warehouseAvoidPadding = 0.9f;
        [SerializeField] private Vector3 depositDropPoint = new Vector3(0f, 0f, 3.6f);

        private SnowContainer snowContainer;
        private SnowClearerAgent clearerAgent;
        private Transform meltingTarget;
        private int robotIndex;
        private float moveSpeed = 5.2f;
        private float coinMultiplier = 1.0f;
        private RobotState currentState = RobotState.SeekingSnow;
        private float searchTimer;
        private Vector3 currentSnowTarget;
        private bool hasSnowTarget;
        private Vector3 visualsBaseLocalPos;
        private float currentSnowLift;
        private float coinBuffer;
        private float flyTimer;

        public RobotState CurrentState => currentState;
        public float MoveSpeed => moveSpeed;
        public float CoinMultiplier => coinMultiplier;

        private void Awake()
        {
            // Ensure legacy NavMeshAgent (if present) never fights lightweight transform steering.
            NavMeshAgent legacyAgent = GetComponent<NavMeshAgent>();
            if (legacyAgent != null)
                legacyAgent.enabled = false;

            snowContainer = GetComponent<SnowContainer>();
            clearerAgent = GetComponent<SnowClearerAgent>();

            if (visualsRoot == null)
                visualsRoot = transform.Find("Visuals");

            if (visualsRoot != null)
                visualsBaseLocalPos = visualsRoot.localPosition;
        }

        public void Initialize(
            Transform meltingStationTarget,
            int index,
            float speed,
            float clearPower,
            float clearRadius,
            float bagCapacity,
            float rewardCoinMult = 1.0f)
        {
            meltingTarget = meltingStationTarget;
            robotIndex = index;
            moveSpeed = Mathf.Max(1.5f, speed);
            coinMultiplier = Mathf.Max(1.0f, rewardCoinMult);

            if (snowContainer != null)
                snowContainer.SetMaxCapacity(bagCapacity);

            if (clearerAgent != null)
            {
                clearerAgent.SetToolProfile(clearRadius, clearPower, 3.5f, false, 1.4f, 0.14f, 3, "snow_bot");
                clearerAgent.SetEmitFeedback(false);
                clearerAgent.SetClearingEnabled(true);
            }

            currentState = RobotState.SeekingSnow;
            searchTimer = 0f;
            hasSnowTarget = false;
        }

        public void UpdateUpgradedStats(
            float speed,
            float clearPower,
            float clearRadius = -1f,
            float bagCapacity = -1f,
            float rewardCoinMult = -1f)
        {
            moveSpeed = Mathf.Max(1.5f, speed);
            if (rewardCoinMult > 0f)
                coinMultiplier = rewardCoinMult;

            if (snowContainer != null && bagCapacity > 0f)
                snowContainer.SetMaxCapacity(bagCapacity);

            if (clearerAgent != null)
            {
                float r = clearRadius > 0f ? clearRadius : clearerAgent.ClearingRadius;
                clearerAgent.SetStats(r, clearPower);
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
                return;

            float dt = Time.deltaTime;
            bool isMoving = false;

            switch (currentState)
            {
                case RobotState.SeekingSnow:
                case RobotState.ClearingSnow:
                    isMoving = UpdateSnowCollection(dt);
                    break;
                case RobotState.ReturningToBase:
                    isMoving = UpdateReturnToBase(dt);
                    break;
                case RobotState.Depositing:
                    UpdateDepositing(dt);
                    break;
                case RobotState.Idle:
                    isMoving = UpdateIdle(dt);
                    break;
            }

            UpdateVerticalHeight(dt);
            AnimateVisuals(isMoving);
        }

        private bool UpdateSnowCollection(float dt)
        {
            if (snowContainer != null && snowContainer.IsFull)
            {
                SwitchToReturnToBase();
                return false;
            }

            searchTimer -= dt;
            float distSqToTarget = hasSnowTarget
                ? (new Vector2(transform.position.x - currentSnowTarget.x, transform.position.z - currentSnowTarget.z)).sqrMagnitude
                : 0f;

            bool needNewTarget = !hasSnowTarget || searchTimer <= 0f || distSqToTarget < 1.2f;
            if (needNewTarget)
            {
                searchTimer = searchInterval;
                SnowGridManager grid = SnowGridManager.Instance;
                if (grid != null && grid.TryFindNearestSnowCell(transform.position, robotIndex, out Vector3 foundPos))
                {
                    currentSnowTarget = foundPos;
                    hasSnowTarget = true;
                }
                else
                {
                    hasSnowTarget = false;
                    if (snowContainer != null && !snowContainer.IsEmpty)
                        SwitchToReturnToBase();
                    else
                        currentState = RobotState.Idle;
                    return false;
                }
            }

            currentState = clearerAgent != null && clearerAgent.IsActivelyClearing
                ? RobotState.ClearingSnow
                : RobotState.SeekingSnow;

            return MoveToward(currentSnowTarget, dt);
        }

        private void SwitchToReturnToBase()
        {
            currentState = RobotState.ReturningToBase;
            hasSnowTarget = false;
        }

        private bool UpdateReturnToBase(float dt)
        {
            Vector3 dropGoal = GetSafeDropPoint();
            float dx = transform.position.x - dropGoal.x;
            float dz = transform.position.z - dropGoal.z;
            if (dx * dx + dz * dz <= depositDistance * depositDistance)
            {
                currentState = RobotState.Depositing;
                return false;
            }

            return MoveToward(dropGoal, dt);
        }

        private void UpdateDepositing(float dt)
        {
            if (snowContainer == null || snowContainer.IsEmpty)
            {
                SnowGridManager grid = SnowGridManager.Instance;
                if (grid != null && grid.RemainingSnow > 0.01f)
                {
                    currentState = RobotState.SeekingSnow;
                    searchTimer = 0f;
                }
                else
                {
                    currentState = RobotState.Idle;
                }
                return;
            }

            float withdrawn = snowContainer.WithdrawSnowWithValue(depositDrainRate * dt, out float weightedValue);
            if (withdrawn > 0f)
            {
                coinBuffer += weightedValue * coinsPerSnowUnit * coinMultiplier;
                if (snowContainer.IsEmpty && coinBuffer >= 0.05f && coinBuffer < 0.10f)
                    coinBuffer = 0.10f;

                int tenths = Mathf.FloorToInt(coinBuffer * 10f + 0.0001f);
                if (tenths > 0)
                {
                    double payout = tenths * 0.10;
                    coinBuffer = Mathf.Max(0f, coinBuffer - (float)payout);
                    UpgradeManager.Instance?.AddMoney(payout);
                    AudioManager.Instance?.PlayCoinDeposit();
                }

                flyTimer -= dt;
                if (flyTimer <= 0f)
                {
                    flyTimer = 0.08f;
                    if (SnowFlyEffectPool.Instance != null)
                    {
                        Transform target = meltingTarget != null ? meltingTarget : transform;
                        SnowFlyEffectPool.Instance.SpawnFlyChunk(transform.position + Vector3.up * 0.7f, target, 0.24f, 0.45f);
                    }
                }
            }
        }

        private bool UpdateIdle(float dt)
        {
            SnowGridManager grid = SnowGridManager.Instance;
            if (grid != null && grid.RemainingSnow > 0.01f && !grid.IsMapCompleted)
            {
                currentState = RobotState.SeekingSnow;
                searchTimer = 0f;
                return false;
            }

            Vector3 standby = GetSafeDropPoint() + new Vector3((robotIndex - 2f) * 1.35f, 0f, 1.2f);
            float dx = transform.position.x - standby.x;
            float dz = transform.position.z - standby.z;
            if (dx * dx + dz * dz > 0.6f * 0.6f)
                return MoveToward(standby, dt);

            return false;
        }

        private Vector3 GetSafeDropPoint()
        {
            Vector3 p = depositDropPoint;
            if (SnowGridManager.Instance != null)
                p = SnowGridManager.Instance.ResolveOutOfIndoorExclusion(p, warehouseAvoidPadding);
            return p;
        }

        private bool MoveToward(Vector3 targetWorldPos, float dt)
        {
            Vector3 pos = transform.position;
            Vector3 flatDelta = new Vector3(targetWorldPos.x - pos.x, 0f, targetWorldPos.z - pos.z);
            float dist = flatDelta.magnitude;
            if (dist < 0.05f)
                return false;

            Vector3 dir = flatDelta / dist;
            float step = Mathf.Min(dist, moveSpeed * dt);
            Vector3 nextPos = pos + dir * step;

            SnowGridManager grid = SnowGridManager.Instance;
            if (grid != null)
            {
                if (grid.IsPointInsideIndoorExclusion(nextPos, warehouseAvoidPadding))
                {
                    Vector3 pushed = grid.ResolveOutOfIndoorExclusion(nextPos, warehouseAvoidPadding);
                    // Also add slight tangent slide so the bot rounds corners smoothly instead of stalling.
                    Vector3 pushDir = new Vector3(pushed.x - pos.x, 0f, pushed.z - pos.z);
                    if (pushDir.sqrMagnitude < 0.0001f)
                    {
                        Vector3 tangent = Vector3.Cross(Vector3.up, dir) * (robotIndex % 2 == 0 ? 1f : -1f);
                        pushed = grid.ResolveOutOfIndoorExclusion(pos + tangent * (moveSpeed * dt), warehouseAvoidPadding);
                    }
                    nextPos = pushed;
                }

                nextPos = grid.ClampToPlayableBounds(nextPos, 1.8f);
            }

            Vector3 moved = new Vector3(nextPos.x - pos.x, 0f, nextPos.z - pos.z);
            if (moved.sqrMagnitude > 0.00001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moved.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 8.5f);
            }

            transform.position = new Vector3(nextPos.x, pos.y, nextPos.z);
            return moved.sqrMagnitude > 0.000001f;
        }

        private void UpdateVerticalHeight(float dt)
        {
            if (SnowGridManager.Instance == null)
                return;

            float targetY = Mathf.Max(0f, SnowGridManager.Instance.GetSupportYAtWorldPos(transform.position, 0.24f));
            Vector3 p = transform.position;
            p.y = Mathf.Lerp(p.y, targetY, dt * 10f);
            transform.position = p;
        }

        private void AnimateVisuals(bool isMoving)
        {
            if (visualsRoot == null)
                return;

            if (isMoving || (clearerAgent != null && clearerAgent.IsActivelyClearing))
            {
                float bob = Mathf.Sin(Time.time * 14f + robotIndex) * 0.025f;
                visualsRoot.localPosition = visualsBaseLocalPos + new Vector3(0f, bob, 0f);
            }
            else
            {
                visualsRoot.localPosition = Vector3.Lerp(visualsRoot.localPosition, visualsBaseLocalPos, Time.deltaTime * 8f);
            }
        }
    }
}
