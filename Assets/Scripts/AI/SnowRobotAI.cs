using UnityEngine;
using UnityEngine.AI;
using CleanSnow.Core;
using CleanSnow.Snow;

namespace CleanSnow.AI
{
    /// <summary>
    /// Autonomous snow-clearing robot using NavMeshAgent + SnowClearerAgent + SnowContainer.
    /// Loop: Seek nearest snow -> Clear until container full -> Return to MeltingStation to deposit -> Repeat.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(SnowContainer), typeof(SnowClearerAgent))]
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
        [SerializeField] private float searchInterval = 0.45f;
        [SerializeField] private float depositDistance = 2.2f;

        private NavMeshAgent agent;
        private SnowContainer snowContainer;
        private SnowClearerAgent clearerAgent;
        private Transform meltingTarget;
        private int robotIndex;
        private RobotState currentState = RobotState.SeekingSnow;
        private float searchTimer;
        private Vector3 currentSnowTarget;
        private bool hasSnowTarget;
        private Vector3 visualsBaseLocalPos;

        public RobotState CurrentState => currentState;
        public NavMeshAgent Agent => agent;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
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
            float moveSpeed,
            float clearPower,
            float clearRadius,
            float bagCapacity)
        {
            meltingTarget = meltingStationTarget;
            robotIndex = index;

            if (agent != null)
            {
                agent.speed = moveSpeed;
                agent.angularSpeed = 240f;
                agent.acceleration = 14f;
                agent.stoppingDistance = 0.35f;
                agent.autoBraking = false;
            }

            if (snowContainer != null)
                snowContainer.SetMaxCapacity(bagCapacity);

            if (clearerAgent != null)
            {
                clearerAgent.SetStats(clearRadius, clearPower);
                clearerAgent.SetEmitFeedback(false);
                clearerAgent.SetClearingEnabled(true);
            }

            currentState = RobotState.SeekingSnow;
            searchTimer = 0f;
        }

        public void UpdateUpgradedStats(float moveSpeed, float clearPower)
        {
            if (agent != null)
                agent.speed = moveSpeed;

            if (clearerAgent != null)
                clearerAgent.SetStats(clearerAgent.ClearingRadius, clearPower);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            {
                if (agent != null && agent.isOnNavMesh)
                    agent.isStopped = true;
                return;
            }

            if (agent == null || !agent.isOnNavMesh)
                return;

            agent.isStopped = false;
            AnimateVisuals();

            switch (currentState)
            {
                case RobotState.SeekingSnow:
                case RobotState.ClearingSnow:
                    UpdateSnowCollection();
                    break;
                case RobotState.ReturningToBase:
                    UpdateReturnToBase();
                    break;
                case RobotState.Depositing:
                    UpdateDepositing();
                    break;
                case RobotState.Idle:
                    UpdateIdle();
                    break;
            }
        }

        private void UpdateSnowCollection()
        {
            if (snowContainer != null && snowContainer.IsFull)
            {
                SwitchToReturnToBase();
                return;
            }

            searchTimer -= Time.deltaTime;
            bool needNewTarget = !hasSnowTarget || searchTimer <= 0f || Vector3.Distance(transform.position, currentSnowTarget) < 1.1f;

            if (needNewTarget)
            {
                searchTimer = searchInterval;
                SnowGridManager grid = SnowGridManager.Instance;
                if (grid != null && grid.TryFindNearestSnowCell(transform.position, robotIndex, out Vector3 foundPos))
                {
                    currentSnowTarget = foundPos;
                    hasSnowTarget = true;
                    SetNavDestinationSafe(currentSnowTarget);
                    currentState = clearerAgent != null && clearerAgent.IsActivelyClearing
                        ? RobotState.ClearingSnow
                        : RobotState.SeekingSnow;
                }
                else
                {
                    hasSnowTarget = false;
                    if (snowContainer != null && !snowContainer.IsEmpty)
                        SwitchToReturnToBase();
                    else
                        SwitchToIdle();
                }
            }
        }

        private void SwitchToReturnToBase()
        {
            currentState = RobotState.ReturningToBase;
            hasSnowTarget = false;
            if (meltingTarget != null)
                SetNavDestinationSafe(meltingTarget.position);
        }

        private void UpdateReturnToBase()
        {
            if (meltingTarget == null)
            {
                SwitchToIdle();
                return;
            }

            float dist = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(meltingTarget.position.x, 0f, meltingTarget.position.z));

            if (dist <= depositDistance)
            {
                currentState = RobotState.Depositing;
                agent.ResetPath();
            }
            else if (!agent.hasPath || agent.remainingDistance > depositDistance + 1f)
            {
                SetNavDestinationSafe(meltingTarget.position);
            }
        }

        private void UpdateDepositing()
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
                    SwitchToIdle();
                }
            }
        }

        private void SwitchToIdle()
        {
            currentState = RobotState.Idle;
            if (meltingTarget != null)
            {
                Vector3 standby = meltingTarget.position + new Vector3((robotIndex - 1.5f) * 1.3f, 0f, 2.6f);
                SetNavDestinationSafe(standby);
            }
        }

        private void UpdateIdle()
        {
            SnowGridManager grid = SnowGridManager.Instance;
            if (grid != null && grid.RemainingSnow > 0.01f)
            {
                currentState = RobotState.SeekingSnow;
                searchTimer = 0f;
            }
        }

        private void SetNavDestinationSafe(Vector3 targetWorldPos)
        {
            if (NavMesh.SamplePosition(targetWorldPos, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
                agent.SetDestination(hit.position);
            else
                agent.SetDestination(targetWorldPos);
        }

        private void AnimateVisuals()
        {
            if (visualsRoot == null)
                return;

            float speed = agent.velocity.magnitude;

            // NavMesh lives at ground level; ride the visuals on top of snow hills so robots never look buried inside them.
            float targetSnowLift = 0f;
            if (SnowGridManager.Instance != null)
                targetSnowLift = Mathf.Max(0f, SnowGridManager.Instance.GetSupportYAtWorldPos(transform.position, 0.3f) - transform.position.y);
            currentSnowLift = Mathf.Lerp(currentSnowLift, targetSnowLift, Time.deltaTime * 10f);
            Vector3 liftedBase = visualsBaseLocalPos + new Vector3(0f, currentSnowLift / Mathf.Max(0.01f, transform.lossyScale.y), 0f);

            if (speed > 0.2f || (clearerAgent != null && clearerAgent.IsActivelyClearing))
            {
                float bob = Mathf.Sin(Time.time * 12f + robotIndex) * 0.025f;
                visualsRoot.localPosition = liftedBase + new Vector3(0f, bob, 0f);
            }
            else
            {
                visualsRoot.localPosition = Vector3.Lerp(visualsRoot.localPosition, liftedBase, Time.deltaTime * 8f);
            }
        }

        private float currentSnowLift;
    }
}
