using System;
using UnityEngine;

namespace CleanSnow.Snow
{
    /// <summary>
    /// Reusable snow storage container for Player, Robots, and Vehicles.
    /// </summary>
    public class SnowContainer : MonoBehaviour
    {
        [SerializeField] private float maxCapacity = 15f;

        private float storedWeightedSnow;

        public float CurrentSnow { get; private set; }
        public float MaxCapacity => maxCapacity;
        public float RemainingSpace => Mathf.Max(0f, maxCapacity - CurrentSnow);
        public float FillRatio => maxCapacity > 0f ? Mathf.Clamp01(CurrentSnow / maxCapacity) : 0f;
        public bool IsFull => CurrentSnow >= maxCapacity - 0.001f;
        public bool IsEmpty => CurrentSnow <= 0.001f;

        public event Action<float, float> OnSnowChanged;

        public void SetMaxCapacity(float newMax)
        {
            float prev = CurrentSnow;
            maxCapacity = Mathf.Max(1f, newMax);
            CurrentSnow = Mathf.Min(CurrentSnow, maxCapacity);
            if (prev > 0.001f && CurrentSnow < prev)
                storedWeightedSnow *= CurrentSnow / prev;
            OnSnowChanged?.Invoke(CurrentSnow, maxCapacity);
        }

        public float AddSnow(float amount, float coinMultiplier = 1f)
        {
            if (amount <= 0f || IsFull)
                return 0f;

            float accepted = Mathf.Min(amount, RemainingSpace);
            CurrentSnow += accepted;
            storedWeightedSnow += accepted * Mathf.Max(0.1f, coinMultiplier);
            OnSnowChanged?.Invoke(CurrentSnow, maxCapacity);
            return accepted;
        }

        public float WithdrawSnow(float amount)
        {
            return WithdrawSnowWithValue(amount, out _);
        }

        public float WithdrawSnowWithValue(float amount, out float weightedValue)
        {
            weightedValue = 0f;
            if (amount <= 0f || IsEmpty)
                return 0f;

            float prev = CurrentSnow;
            float withdrawn = Mathf.Min(amount, prev);
            float ratio = prev > 0.0001f ? Mathf.Clamp01(withdrawn / prev) : 0f;
            weightedValue = storedWeightedSnow * ratio;
            storedWeightedSnow = Mathf.Max(0f, storedWeightedSnow - weightedValue);

            CurrentSnow = prev - withdrawn;
            if (CurrentSnow < 0.001f)
            {
                CurrentSnow = 0f;
                storedWeightedSnow = 0f;
            }

            OnSnowChanged?.Invoke(CurrentSnow, maxCapacity);
            return withdrawn;
        }

        public void ClearAll()
        {
            CurrentSnow = 0f;
            storedWeightedSnow = 0f;
            OnSnowChanged?.Invoke(CurrentSnow, maxCapacity);
        }
    }
}
