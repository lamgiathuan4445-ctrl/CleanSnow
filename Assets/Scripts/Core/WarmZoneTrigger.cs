using UnityEngine;

namespace CleanSnow.Core
{
    /// <summary>
    /// Marks a trigger volume (such as inside ArcticWarehouse or near MeltingStation)
    /// that warms the player up instead of draining body temperature.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class WarmZoneTrigger : MonoBehaviour
    {
        [Header("Warm Zone Settings")]
        [SerializeField] private float recoveryRatePerSecond = 25f;
        [SerializeField] private string zoneDisplayName = "Nhà kho ấm áp";

        public float RecoveryRatePerSecond => recoveryRatePerSecond;
        public string ZoneDisplayName => zoneDisplayName;

        private void Reset()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box != null)
                box.isTrigger = true;
        }

        private void Awake()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box != null && !box.isTrigger)
                box.isTrigger = true;
        }
    }
}
