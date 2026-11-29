using TMPro;
using UnityEngine;
using CleanSnow.Core;

namespace CleanSnow.UI
{
    /// <summary>
    /// Victory screen displayed when the Player brings the Car Key back to the Parked Car.
    /// </summary>
    public class VictoryPanelUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private UnityEngine.UI.Button replayButton;

        private void Awake()
        {
            if (replayButton != null)
                replayButton.onClick.AddListener(() => GameManager.Instance?.RestartGame());
        }

        public void Show(float clearedPercent, float elapsedSeconds)
        {
            if (panelRoot != null)
                panelRoot.SetActive(true);

            if (statsText != null)
            {
                int mins = Mathf.FloorToInt(elapsedSeconds / 60f);
                int secs = Mathf.FloorToInt(elapsedSeconds % 60f);
                statsText.text = $"Tuyết đã dọn: {clearedPercent:F0}%   •   Thời gian: {mins:00}:{secs:00}";
            }
        }

        public void Hide()
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);
        }
    }
}
