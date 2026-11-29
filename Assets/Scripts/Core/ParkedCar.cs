using UnityEngine;
using CleanSnow.Player;
using CleanSnow.Vehicles;

namespace CleanSnow.Core
{
    /// <summary>
    /// Parked car near spawn that triggers Victory when touched by a Player holding the Car Key.
    /// </summary>
    public class ParkedCar : MonoBehaviour
    {
        [SerializeField] private GameObject readyBeaconVisual;

        public void SetKeyReadyBeacon(bool active)
        {
            if (readyBeaconVisual != null)
                readyBeaconVisual.SetActive(active);
        }

        private void OnTriggerEnter(Collider other)
        {
            TryTriggerVictory(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryTriggerVictory(other);
        }

        private void TryTriggerVictory(Collider other)
        {
            if (GameManager.Instance == null || !GameManager.Instance.HasCarKey)
                return;

            if (GameManager.Instance.CurrentState != GameManager.GameState.Playing)
                return;

            bool isPlayer = other.GetComponentInParent<PlayerController>() != null;
            SnowPlowTruck truck = other.GetComponentInParent<SnowPlowTruck>();
            bool isDrivingTruck = truck != null && truck.IsPlayerDriving;

            if (isPlayer || isDrivingTruck)
                GameManager.Instance.TryCompleteGame();
        }
    }
}
