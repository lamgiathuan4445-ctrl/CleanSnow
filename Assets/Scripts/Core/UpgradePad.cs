using UnityEngine;
using CleanSnow.Player;

namespace CleanSnow.Core
{
    /// <summary>
    /// Upgrade zone trigger. Uses OnTriggerEnter only (not OnTriggerStay) so closing via UI or ESC stays closed.
    /// </summary>
    public class UpgradePad : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null)
                return;

            if (GameManager.Instance != null)
                GameManager.Instance.OpenUpgradePanel();
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null)
                return;

            if (GameManager.Instance != null && GameManager.Instance.IsUpgradePanelOpen)
                GameManager.Instance.CloseUpgradePanel();
        }
    }
}
