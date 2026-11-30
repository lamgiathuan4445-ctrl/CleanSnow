using UnityEngine;
using CleanSnow.Player;

namespace CleanSnow.Core
{
    /// <summary>
    /// Upgrade zone trigger. Uses OnTriggerEnter only (not OnTriggerStay) so closing via UI or ESC stays closed.
    /// </summary>
    public class UpgradePad : MonoBehaviour
    {
        private int playerColliderCount;

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || other.GetComponentInParent<PlayerController>() == null)
                return;

            playerColliderCount++;
            if (playerColliderCount == 1 && GameManager.Instance != null)
                GameManager.Instance.OpenUpgradePanel();
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == null || other.GetComponentInParent<PlayerController>() == null)
                return;

            playerColliderCount = Mathf.Max(0, playerColliderCount - 1);
            if (playerColliderCount == 0 && GameManager.Instance != null && GameManager.Instance.IsUpgradePanelOpen)
                GameManager.Instance.CloseUpgradePanel();
        }
    }
}
