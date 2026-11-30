using UnityEngine;

namespace CleanSnow.Snow
{
    /// <summary>
    /// Modular interface for any snow-clearing actor (FPP Player, AI Robot, Snow Plow Truck).
    /// </summary>
    public interface ISnowClearer
    {
        Vector3 ClearingOrigin { get; }
        Vector3 ClearingForward { get; }
        float ClearingRadius { get; }
        float ClearingPower { get; }
        float FalloffExponent { get; }
        bool UseConeClearing { get; }
        float ConeHalfAngleDegrees { get; }
        bool CanClearSnow { get; }
        Transform CollectTarget { get; }
        void OnSnowCollected(float amount);
    }
}
