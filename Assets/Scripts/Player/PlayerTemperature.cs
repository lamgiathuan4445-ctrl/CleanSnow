using System;
using System.Collections;
using System.Collections.Generic;
using CleanSnow.Core;
using CleanSnow.Snow;
using CleanSnow.Vehicles;
using UnityEngine;

namespace CleanSnow.Player
{
    /// <summary>
    /// Tracks the player's body temperature (0% - 100%) in the Arctic environment.
    /// Recovers rapidly inside WarmZoneTriggers, drains outdoors based on distance from the warehouse
    /// and ThermalSuit level, and safely rescues the player indoors if temperature reaches 0%.
    /// </summary>
    public class PlayerTemperature : MonoBehaviour
    {
        public const string FreezeRescueMessage = "Bạn đã bị cóng lạnh! Đã quay về nhà kho sưởi ấm...";

        [Header("Temperature Range & Drain")]
        [SerializeField] private float maxTemperature = 100f;
        [SerializeField] private float currentTemperature = 100f;
        [SerializeField] private float baseColdDrainPerSecond = 2.75f;
        [SerializeField] private Vector3 warehouseCenter = new Vector3(0f, 0f, -6.0f);
        [SerializeField] private float distanceDrainMinMeters = 12f;
        [SerializeField] private float distanceDrainMaxMeters = 105f;
        [SerializeField] private float maxDistanceDrainMultiplier = 1.55f;
        [SerializeField] private float truckColdDrainMultiplier = 0.65f;

        [Header("Freeze Rescue Settings")]
        [SerializeField] private Vector3 rescuePosition = new Vector3(0f, 0.05f, -7.2f);
        [SerializeField, Range(0f, 1f)] private float rescueSnowLossRatio = 0.30f;
        [SerializeField] private float freezeScreenDuration = 1.0f;
        [SerializeField] private float shiverThreshold = 15f;
        [SerializeField] private float shiverInterval = 0.65f;

        [Header("References")]
        [SerializeField] private SnowContainer snowContainer;
        [SerializeField] private CharacterController characterController;
        [SerializeField] private SnowPlowTruck snowPlowTruck;

        private readonly HashSet<WarmZoneTrigger> activeWarmZones = new HashSet<WarmZoneTrigger>();
        private float coldDrainMultiplier = 1f;
        private float shiverTimer;
        private bool isRescuing;

        public float CurrentTemperature => currentTemperature;
        public float MaxTemperature => maxTemperature;
        public float NormalizedTemperature => maxTemperature > 0.001f ? Mathf.Clamp01(currentTemperature / maxTemperature) : 0f;
        public float ColdDrainMultiplier => coldDrainMultiplier;
        public bool IsRescuing => isRescuing;
        public bool IsInWarmZone => GetHighestWarmRate() > 0f;

        public event Action<float, float, bool> OnTemperatureChanged;
        public event Action<float, string> OnPlayerFrozen;

        private void Awake()
        {
            if (snowContainer == null)
                snowContainer = GetComponent<SnowContainer>();
            if (characterController == null)
                characterController = GetComponent<CharacterController>();

            currentTemperature = Mathf.Clamp(currentTemperature, 0f, maxTemperature);
        }

        private void Start()
        {
            if (snowPlowTruck == null)
                snowPlowTruck = FindFirstObjectByType<SnowPlowTruck>();

            RefreshWarmZoneOverlap();
            OnTemperatureChanged?.Invoke(currentTemperature, maxTemperature, IsInWarmZone);
        }

        private void Update()
        {
            if (isRescuing)
                return;

            if (GameManager.Instance != null && GameManager.Instance.IsGameplayInputLocked)
                return;

            float warmRate = GetHighestWarmRate();
            bool isWarm = warmRate > 0f;
            float prevTemp = currentTemperature;

            if (isWarm)
            {
                currentTemperature = Mathf.Min(maxTemperature, currentTemperature + warmRate * Time.deltaTime);
                shiverTimer = 0f;
            }
            else
            {
                float drainRate = ComputeOutdoorDrainRate();
                currentTemperature = Mathf.Max(0f, currentTemperature - drainRate * Time.deltaTime);

                if (currentTemperature <= shiverThreshold && currentTemperature > 0f)
                {
                    shiverTimer -= Time.deltaTime;
                    if (shiverTimer <= 0f)
                    {
                        shiverTimer = shiverInterval;
                        if (FeedbackManager.Instance != null)
                            FeedbackManager.Instance.PlayCameraShake(0.0085f, 0.12f);
                    }
                }
                else
                {
                    shiverTimer = 0f;
                }
            }

            if (!Mathf.Approximately(prevTemp, currentTemperature))
                OnTemperatureChanged?.Invoke(currentTemperature, maxTemperature, isWarm);

            if (currentTemperature <= 0f)
                StartCoroutine(FreezeRescueRoutine());
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null)
                return;

            WarmZoneTrigger zone = other.GetComponent<WarmZoneTrigger>() ?? other.GetComponentInParent<WarmZoneTrigger>();
            if (zone == null)
                return;

            bool wasWarm = IsInWarmZone;
            if (activeWarmZones.Add(zone) && !wasWarm)
                OnTemperatureChanged?.Invoke(currentTemperature, maxTemperature, true);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == null)
                return;

            WarmZoneTrigger zone = other.GetComponent<WarmZoneTrigger>() ?? other.GetComponentInParent<WarmZoneTrigger>();
            if (zone == null)
                return;

            if (activeWarmZones.Remove(zone))
                OnTemperatureChanged?.Invoke(currentTemperature, maxTemperature, IsInWarmZone);
        }

        /// <summary>
        /// Sets the outdoor cold drain multiplier applied by ThermalSuit upgrades.
        /// </summary>
        public void SetColdDrainMultiplier(float multiplier)
        {
            coldDrainMultiplier = Mathf.Clamp(multiplier, 0.1f, 2f);
        }

        /// <summary>
        /// Explicitly sets current temperature (clamped between 0 and maxTemperature) and notifies listeners.
        /// </summary>
        public void SetTemperature(float value)
        {
            currentTemperature = Mathf.Clamp(value, 0f, maxTemperature);
            OnTemperatureChanged?.Invoke(currentTemperature, maxTemperature, IsInWarmZone);
        }

        /// <summary>
        /// Re-scans overlapping WarmZoneTriggers at the player's current position.
        /// </summary>
        public void RefreshWarmZoneOverlap()
        {
            activeWarmZones.Clear();
            Vector3 probeCenter = transform.position + Vector3.up * 0.9f;
            Collider[] hits = Physics.OverlapBox(
                probeCenter,
                new Vector3(0.45f, 0.9f, 0.45f),
                Quaternion.identity,
                ~0,
                QueryTriggerInteraction.Collide);

            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null)
                    continue;

                WarmZoneTrigger zone = hits[i].GetComponent<WarmZoneTrigger>() ?? hits[i].GetComponentInParent<WarmZoneTrigger>();
                if (zone != null && zone.isActiveAndEnabled)
                    activeWarmZones.Add(zone);
            }
        }

        private float ComputeOutdoorDrainRate()
        {
            Vector3 flatPlayer = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 flatWarehouse = new Vector3(warehouseCenter.x, 0f, warehouseCenter.z);
            float distance = Vector3.Distance(flatPlayer, flatWarehouse);

            float t = Mathf.InverseLerp(distanceDrainMinMeters, distanceDrainMaxMeters, distance);
            float distanceMult = Mathf.Lerp(1f, maxDistanceDrainMultiplier, t);
            float truckMult = (snowPlowTruck != null && snowPlowTruck.IsPlayerDriving) ? truckColdDrainMultiplier : 1f;

            return baseColdDrainPerSecond * distanceMult * coldDrainMultiplier * truckMult;
        }

        private float GetHighestWarmRate()
        {
            float best = 0f;
            activeWarmZones.RemoveWhere(z => z == null || !z.isActiveAndEnabled || !z.gameObject.activeInHierarchy);
            foreach (WarmZoneTrigger zone in activeWarmZones)
            {
                if (zone.RecoveryRatePerSecond > best)
                    best = zone.RecoveryRatePerSecond;
            }
            return best;
        }

        private IEnumerator FreezeRescueRoutine()
        {
            isRescuing = true;

            if (snowPlowTruck != null && snowPlowTruck.IsPlayerDriving)
                snowPlowTruck.ExitTruck();

            float snowLost = 0f;
            if (snowContainer != null && snowContainer.CurrentSnow > 0.01f)
            {
                float targetLoss = Mathf.Round(snowContainer.CurrentSnow * rescueSnowLossRatio * 10f) * 0.1f;
                if (targetLoss <= 0f)
                    targetLoss = Mathf.Min(snowContainer.CurrentSnow, snowContainer.CurrentSnow * rescueSnowLossRatio);
                snowLost = snowContainer.WithdrawSnow(targetLoss);
            }

            OnPlayerFrozen?.Invoke(snowLost, FreezeRescueMessage);

            // Brief pause at the freeze flash peak before restoring warmth inside the warehouse.
            yield return new WaitForSeconds(freezeScreenDuration * 0.35f);

            bool hadCharController = characterController != null && characterController.enabled;
            if (hadCharController)
                characterController.enabled = false;

            transform.position = rescuePosition;

            if (hadCharController)
                characterController.enabled = true;

            Physics.SyncTransforms();
            RefreshWarmZoneOverlap();

            currentTemperature = maxTemperature;
            shiverTimer = 0f;
            OnTemperatureChanged?.Invoke(currentTemperature, maxTemperature, IsInWarmZone);

            yield return new WaitForSeconds(freezeScreenDuration * 0.65f);
            isRescuing = false;
        }
    }
}
