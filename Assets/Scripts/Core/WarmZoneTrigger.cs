using UnityEngine;

namespace CleanSnow.Core
{
    /// <summary>
    /// Marks a trigger volume (such as inside ArcticWarehouse, near MeltingStation, or around HeatBeacon)
    /// that warms the player up instead of draining body temperature.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class WarmZoneTrigger : MonoBehaviour
    {
        [Header("Warm Zone Settings")]
        [SerializeField] private float recoveryRatePerSecond = 25f;
        [SerializeField] private string zoneDisplayName = "Nhà kho ấm áp";

        public float RecoveryRatePerSecond => recoveryRatePerSecond;
        public string ZoneDisplayName => zoneDisplayName;

        private void Reset()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            if (col != null && !col.isTrigger)
                col.isTrigger = true;
        }
    }
}
