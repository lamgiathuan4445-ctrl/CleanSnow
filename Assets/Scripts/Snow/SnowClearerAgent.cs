using UnityEngine;
using CleanSnow.Audio;
using CleanSnow.Core;
using CleanSnow.Player;

namespace CleanSnow.Snow
{
    /// <summary>
    /// Modular snow-clearing component supporting Crosshair Raycast (FPP Player) and Transform Offset (AI/Truck).
    /// </summary>
    public class SnowClearerAgent : MonoBehaviour, ISnowClearer
    {
        public enum ClearingOriginMode
        {
            CrosshairRaycast,
            TransformOffset
        }

        [Header("Mode & Raycast")]
        [SerializeField] private ClearingOriginMode originMode = ClearingOriginMode.CrosshairRaycast;
        [SerializeField] private Camera raycastCamera;
        [SerializeField] private float reachDistance = 2.8f;
        [SerializeField] private LayerMask groundLayerMask = ~0;
        [SerializeField] private Vector3 transformOffset = Vector3.zero;

        [Header("Clearing Stats & Links")]
        [SerializeField] private Transform collectTarget;
        [SerializeField] private SnowContainer snowContainer;
        [SerializeField] private ClearingRangeIndicator rangeIndicator;
        [SerializeField] private float clearingRadius = 0.75f;
        [SerializeField] private float clearingPower = 0.65f;
        [SerializeField] private float falloffExponent = 2.4f;
        [SerializeField] private bool useConeClearing;
        [SerializeField] private float coneHalfAngleDegrees = 45f;
        [SerializeField] private float flyEffectInterval = 0.22f;
        [SerializeField] private int burstParticleCount = 2;
        [SerializeField] private string activeToolId = "bare_hands";
        [SerializeField] private bool emitPlayerFeedback = true;
        [SerializeField] private bool clearingEnabled = true;

        private float flyEffectTimer;
        private float pendingSnowUnits;
        private float pendingWeightedUnits;
        private float bareHandsScoopTimer;

        public Vector3 ClearingOrigin { get; private set; }
        public Vector3 ClearingForward
        {
            get
            {
                Vector3 f = raycastCamera != null && originMode == ClearingOriginMode.CrosshairRaycast
                    ? raycastCamera.transform.forward
                    : transform.forward;
                f.y = 0f;
                return f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
            }
        }
        public float ClearingRadius => clearingRadius;
        public float ClearingPower => clearingPower;
        public float FalloffExponent => falloffExponent;
        public bool UseConeClearing => useConeClearing;
        public float ConeHalfAngleDegrees => coneHalfAngleDegrees;
        public Transform CollectTarget => collectTarget != null ? collectTarget : transform;

        public bool IsAimingAtValidGround { get; private set; }
        public bool IsAimingAtSnow { get; private set; }
        public bool IsActivelyClearing { get; private set; }

        public bool CanClearSnow =>
            clearingEnabled &&
            IsAimingAtValidGround &&
            snowContainer != null &&
            !snowContainer.IsFull &&
            !IsPausedByGameState();

        private bool IsPausedByGameState()
        {
            if (GameManager.Instance == null)
                return false;

            return originMode == ClearingOriginMode.CrosshairRaycast
                ? GameManager.Instance.IsGameplayInputLocked
                : GameManager.Instance.CurrentState != GameManager.GameState.Playing;
        }

        public void SetClearingEnabled(bool enabledState)
        {
            clearingEnabled = enabledState;
            if (!clearingEnabled)
                IsActivelyClearing = false;
        }

        public void SetEmitFeedback(bool emit)
        {
            emitPlayerFeedback = emit;
        }

        public void SetStats(float radius, float power)
        {
            clearingRadius = Mathf.Max(0.2f, radius);
            clearingPower = Mathf.Max(0.1f, power);

            if (rangeIndicator != null)
                rangeIndicator.SetRadius(clearingRadius);
        }

        public void SetToolProfile(float radius, float power, float reach, bool isCone)
        {
            SetToolProfile(radius, power, reach, isCone, 1.5f, 0.09f, 5, activeToolId);
        }

        public void SetToolProfile(
            float radius,
            float power,
            float reach,
            bool isCone,
            float falloffExp,
            float flyInterval,
            int burstCount,
            string toolId)
        {
            clearingRadius = Mathf.Max(0.2f, radius);
            clearingPower = Mathf.Max(0.1f, power);
            reachDistance = Mathf.Max(1.5f, reach);
            useConeClearing = isCone;
            falloffExponent = Mathf.Clamp(falloffExp, 0.8f, 3.5f);
            flyEffectInterval = Mathf.Max(0.04f, flyInterval);
            burstParticleCount = Mathf.Max(1, burstCount);
            if (!string.IsNullOrEmpty(toolId))
                activeToolId = toolId;

            if (rangeIndicator != null)
                rangeIndicator.SetRadius(clearingRadius);
        }

        public void SetRangeIndicator(ClearingRangeIndicator indicator)
        {
            rangeIndicator = indicator;
            if (rangeIndicator != null)
                rangeIndicator.SetRadius(clearingRadius);
        }

        public void OnSnowCollected(float amount)
        {
            if (snowContainer != null && amount > 0f)
                snowContainer.AddSnow(amount, 1f);
        }

        public void OnSnowCollected(float amount, float coinMultiplier)
        {
            if (snowContainer != null && amount > 0f)
                snowContainer.AddSnow(amount, coinMultiplier);
        }

        private void Start()
        {
            if (rangeIndicator != null)
                rangeIndicator.SetRadius(clearingRadius);
        }

        private void Update()
        {
            if (!clearingEnabled || IsPausedByGameState())
            {
                IsAimingAtValidGround = false;
                IsAimingAtSnow = false;
                IsActivelyClearing = false;
                if (rangeIndicator != null)
                    rangeIndicator.SetVisible(false);
                return;
            }

            if (!UpdateClearingOrigin())
            {
                IsAimingAtSnow = false;
                IsActivelyClearing = false;
                if (rangeIndicator != null)
                    rangeIndicator.SetVisible(false);
                return;
            }

            SnowGridManager grid = SnowGridManager.Instance;
            if (grid == null)
            {
                IsAimingAtSnow = false;
                IsActivelyClearing = false;
                return;
            }

            IsAimingAtSnow = grid.HasSnowForClearer(this);

            bool bagFull = snowContainer != null && snowContainer.IsFull;
            bool isThermal = activeToolId == "thermal_melter";
            if (rangeIndicator != null)
            {
                float surfaceY = Mathf.Max(ClearingOrigin.y, grid.GetSnowHeightAtWorldPos(ClearingOrigin));
                Vector3 indicatorPos = new Vector3(ClearingOrigin.x, surfaceY, ClearingOrigin.z);
                Vector3 surfaceNormal = grid.GetSnowNormalAtWorldPos(ClearingOrigin);
                rangeIndicator.UpdatePose(indicatorPos, surfaceNormal, true, bagFull, useConeClearing, isThermal);
            }

            if (!CanClearSnow || !IsAimingAtSnow)
            {
                IsActivelyClearing = false;
                if (!IsAimingAtSnow)
                    bareHandsScoopTimer = 0f;
                return;
            }

            if (emitPlayerFeedback && activeToolId == "bare_hands")
            {
                IsActivelyClearing = true;
                bareHandsScoopTimer -= Time.deltaTime;
                if (bareHandsScoopTimer > 0f)
                    return;

                bareHandsScoopTimer = 0.42f;
                float strokeCleared = grid.ClearSnowInRadius(
                    this,
                    1.0f,
                    0.42f,
                    out Vector3 strokeHitPos,
                    out int strokeTier,
                    out float strokeWeighted);

                if (strokeCleared > 0f && Mathf.FloorToInt(snowContainer.RemainingSpace + 0.001f) >= 1)
                {
                    float avgMult = strokeWeighted / Mathf.Max(0.0001f, strokeCleared);
                    OnSnowCollected(1f, avgMult);
                    AchievementManager.Instance?.RecordSnowballsDug(1);

                    if (AudioManager.Instance != null)
                        AudioManager.Instance.PlaySnowScoop(strokeTier >= 2, false);

                    if (SnowFlyEffectPool.Instance != null)
                    {
                        SnowFlyEffectPool.Instance.SpawnFlyChunk(strokeHitPos + Vector3.up * 0.14f, CollectTarget);
                        SnowFlyEffectPool.Instance.PlaySnowBurst(strokeHitPos, burstParticleCount);
                    }
                }
                return;
            }

            float cleared = grid.ClearSnowInRadius(
                this,
                snowContainer.RemainingSpace,
                Time.deltaTime,
                out Vector3 hitSnowPos,
                out int brokenLayerTier,
                out float weightedCollected);

            if (cleared > 0f)
            {
                pendingSnowUnits += cleared;
                pendingWeightedUnits += weightedCollected;
                IsActivelyClearing = true;

                int maxWholeRoom = Mathf.FloorToInt(snowContainer.RemainingSpace + 0.001f);
                int wholeBalls = Mathf.Min(Mathf.FloorToInt(pendingSnowUnits + 0.0001f), maxWholeRoom);

                if (wholeBalls >= 1)
                {
                    float avgMult = pendingWeightedUnits / Mathf.Max(0.0001f, pendingSnowUnits);
                    pendingSnowUnits = Mathf.Max(0f, pendingSnowUnits - wholeBalls);
                    pendingWeightedUnits = Mathf.Max(0f, pendingWeightedUnits - wholeBalls * avgMult);

                    OnSnowCollected(wholeBalls, avgMult);
                    AchievementManager.Instance?.RecordSnowballsDug(wholeBalls);

                    if (emitPlayerFeedback && AudioManager.Instance != null)
                        AudioManager.Instance.PlaySnowScoop(brokenLayerTier >= 2, useConeClearing);

                    if (brokenLayerTier >= 2)
                    {
                        if (SnowFlyEffectPool.Instance != null)
                            SnowFlyEffectPool.Instance.PlaySnowBurst(hitSnowPos, 10);

                        if (emitPlayerFeedback && FeedbackManager.Instance != null)
                            FeedbackManager.Instance.PlaySnowBreakFeedback(brokenLayerTier);
                    }

                    flyEffectTimer -= Time.deltaTime;
                    if (flyEffectTimer <= 0f)
                    {
                        flyEffectTimer = flyEffectInterval;
                        if (SnowFlyEffectPool.Instance != null)
                        {
                            SnowFlyEffectPool.Instance.SpawnFlyChunk(hitSnowPos + Vector3.up * 0.14f, CollectTarget);
                            SnowFlyEffectPool.Instance.PlaySnowBurst(hitSnowPos, burstParticleCount);
                        }
                    }
                }
            }
            else
            {
                IsActivelyClearing = false;
            }
        }

        private bool UpdateClearingOrigin()
        {
            if (originMode == ClearingOriginMode.TransformOffset)
            {
                ClearingOrigin = transform.TransformPoint(transformOffset);
                IsAimingAtValidGround = true;
                return true;
            }

            if (raycastCamera == null)
                raycastCamera = Camera.main;

            if (raycastCamera == null)
            {
                IsAimingAtValidGround = false;
                return false;
            }

            Ray ray = raycastCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            // Raymarch the elevated snow mesh first so players can directly carve 3.5m - 6.5m snow mountain slopes.
            if (SnowGridManager.Instance != null &&
                SnowGridManager.Instance.RaycastSnowSurface(ray, reachDistance, out Vector3 snowHit))
            {
                ClearingOrigin = snowHit;
                IsAimingAtValidGround = true;
                return true;
            }

            if (Physics.Raycast(ray, out RaycastHit hit, reachDistance, groundLayerMask, QueryTriggerInteraction.Ignore))
            {
                ClearingOrigin = hit.point;
                IsAimingAtValidGround = true;
                return true;
            }

            IsAimingAtValidGround = false;
            return false;
        }
    }
}
