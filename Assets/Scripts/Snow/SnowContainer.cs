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

        public float CurrentSnow { get; private set; }
        public float MaxCapacity => maxCapacity;
        public float RemainingSpace => Mathf.Max(0f, maxCapacity - CurrentSnow);
        public float FillRatio => maxCapacity > 0f ? Mathf.Clamp01(CurrentSnow / maxCapacity) : 0f;
        public bool IsFull => CurrentSnow >= maxCapacity - 0.001f;
        public bool IsEmpty => CurrentSnow <= 0.001f;

        public event Action<float, float> OnSnowChanged;

        public void SetMaxCapacity(float newMax)
        {
            maxCapacity = Mathf.Max(1f, newMax);
            CurrentSnow = Mathf.Min(CurrentSnow, maxCapacity);
            OnSnowChanged?.Invoke(CurrentSnow, maxCapacity);
        }

        public float AddSnow(float amount)
        {
            if (amount <= 0f || IsFull)
                return 0f;

            float accepted = Mathf.Min(amount, RemainingSpace);
            CurrentSnow += accepted;
            OnSnowChanged?.Invoke(CurrentSnow, maxCapacity);
            return accepted;
        }

        public float WithdrawSnow(float amount)
        {
            if (amount <= 0f || IsEmpty)
                return 0f;

            float withdrawn = Mathf.Min(amount, CurrentSnow);
            CurrentSnow -= withdrawn;
            if (CurrentSnow < 0.001f)
                CurrentSnow = 0f;

            OnSnowChanged?.Invoke(CurrentSnow, maxCapacity);
            return withdrawn;
        }

        public void ClearAll()
        {
            CurrentSnow = 0f;
            OnSnowChanged?.Invoke(CurrentSnow, maxCapacity);
        }
    }
}
