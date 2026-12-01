using System.Collections.Generic;
using UnityEngine;
using CleanSnow.Audio;
using CleanSnow.Snow;
using CleanSnow.UI;
using CleanSnow.Upgrades;

namespace CleanSnow.Core
{
    /// <summary>
    /// Warm melting station near spawn that drains snow containers into Coins with floating popup feedback.
    /// </summary>
    public class MeltingStation : MonoBehaviour
    {
        [SerializeField] private Transform depositPoint;
        [SerializeField] private float drainRate = 30f;
        [SerializeField] private float coinsPerSnowUnit = 0.1f;
        [SerializeField] private float flyEffectInterval = 0.06f;

        [Header("Stage 2 Floating Coins")]
        [SerializeField] private FloatingCoinText floatingCoinPrefab;
        [SerializeField] private float coinPopupInterval = 0.22f;

        private readonly HashSet<SnowContainer> activeContainers = new HashSet<SnowContainer>();
        private readonly Queue<FloatingCoinText> popupPool = new Queue<FloatingCoinText>();
        private double moneyBuffer;
        private int popupCoinAccumulator;
        private float flyTimer;
        private float popupTimer;

        private void OnTriggerEnter(Collider other)
        {
            SnowContainer container = other.GetComponentInParent<SnowContainer>();
            if (container != null)
                activeContainers.Add(container);
        }

        private void OnTriggerExit(Collider other)
        {
            SnowContainer container = other.GetComponentInParent<SnowContainer>();
            if (container != null)
                activeContainers.Remove(container);
        }

        private void Update()
        {
            if (activeContainers.Count == 0)
            {
                FlushPendingPopup();
                return;
            }

            flyTimer -= Time.deltaTime;
            bool shouldSpawnFly = flyTimer <= 0f;
            if (shouldSpawnFly)
                flyTimer = flyEffectInterval;

            popupTimer -= Time.deltaTime;
            bool anyEmptiedNow = false;

            foreach (SnowContainer container in activeContainers)
            {
                if (container == null || container.IsEmpty)
                    continue;

                float withdrawn = container.WithdrawSnowWithValue(drainRate * Time.deltaTime, out float weightedValue);
                if (withdrawn <= 0f)
                    continue;

                moneyBuffer += (double)weightedValue * coinsPerSnowUnit;

                if (container.IsEmpty && moneyBuffer >= 0.05 && moneyBuffer < 0.10)
                    moneyBuffer = 0.10;

                int tenths = Mathf.FloorToInt((float)(moneyBuffer * 10.0 + 0.0001));
                if (tenths > 0)
                {
                    double payout = tenths * 0.10;
                    moneyBuffer = System.Math.Max(0.0, moneyBuffer - payout);
                    popupCoinAccumulator += Mathf.Max(1, Mathf.RoundToInt((float)payout));
                    UpgradeManager.Instance?.AddMoney(payout);
                    AudioManager.Instance?.PlayCoinDeposit();
                }

                if (container.IsEmpty)
                    anyEmptiedNow = true;

                if (shouldSpawnFly && SnowFlyEffectPool.Instance != null && depositPoint != null)
                {
                    SnowFlyEffectPool.Instance.SpawnFlyChunk(
                        container.transform.position + Vector3.up * 1.0f,
                        depositPoint,
                        0.26f,
                        0.5f);
                }
            }

            if (popupCoinAccumulator > 0 && (popupTimer <= 0f || anyEmptiedNow))
            {
                popupTimer = coinPopupInterval;
                FlushPendingPopup();
            }
        }

        private void FlushPendingPopup()
        {
            if (popupCoinAccumulator <= 0 || floatingCoinPrefab == null)
            {
                popupCoinAccumulator = 0;
                return;
            }

            int amount = popupCoinAccumulator;
            popupCoinAccumulator = 0;

            Vector3 spawnBase = depositPoint != null ? depositPoint.position : transform.position + Vector3.up * 1.2f;
            Vector3 jitter = new Vector3(Random.Range(-0.25f, 0.25f), 0.25f, Random.Range(-0.25f, 0.25f));

            FloatingCoinText popup = popupPool.Count > 0 ? popupPool.Dequeue() : Instantiate(floatingCoinPrefab, transform);
            popup.Launch(spawnBase + jitter, amount, ReturnPopupToPool);
        }

        private void ReturnPopupToPool(FloatingCoinText popup)
        {
            if (popup != null)
                popupPool.Enqueue(popup);
        }
    }
}
