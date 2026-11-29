using UnityEngine;
using CleanSnow.Audio;
using CleanSnow.Player;
using CleanSnow.Snow;
using CleanSnow.Vehicles;

namespace CleanSnow.Core
{
    /// <summary>
    /// Hidden car key buried beneath the outer snowfield. Checks snow height at (X, Z) and reveals when below threshold.
    /// </summary>
    public class HiddenCarKey : MonoBehaviour
    {
        [SerializeField] private Transform visualsRoot;
        [SerializeField] private SphereCollider pickupTrigger;
        [SerializeField] private Light glowLight;
        [SerializeField] private GameObject lightBeaconPillar;
        [SerializeField] private float pickupRadius = 1.5f;
        [SerializeField] private float revealSnowHeightThreshold = 0.05f;
        [SerializeField] private float revealHeight = 0.42f;
        [SerializeField] private float bobHeight = 0.14f;
        [SerializeField] private float bobSpeed = 2.6f;
        [SerializeField] private float spinSpeed = 95f;

        private bool isBound;
        private bool isRevealed;
        private bool isCollected;
        private float revealAnimProgress;

        public bool IsRevealed => isRevealed;

        private void Awake()
        {
            if (visualsRoot == null && transform.childCount > 0)
                visualsRoot = transform.GetChild(0);

            if (pickupTrigger == null)
                pickupTrigger = GetComponent<SphereCollider>();

            if (pickupTrigger != null)
            {
                pickupTrigger.isTrigger = true;
                pickupTrigger.radius = pickupRadius;
            }
        }

        /// <summary>
        /// Places the key near the Parked Car in a hidden state until 100% map completion triggers SpawnRewardKey().
        /// </summary>
        public void PrepareFor100PercentReward(Vector3 worldPos)
        {
            isBound = false;
            isCollected = false;
            isRevealed = false;
            revealAnimProgress = 0f;
            transform.position = new Vector3(worldPos.x, 0f, worldPos.z);
            SetHiddenState();
        }

        /// <summary>
        /// Reveals the radiant Car Key and vertical light beacon once 100% of all map snow is cleared.
        /// </summary>
        public void SpawnRewardKey()
        {
            RevealKey(playFeedback: true);
        }

        public void BindToWorldPosition(Vector3 worldPos, float threshold = 0.05f)
        {
            isBound = true;
            isCollected = false;
            isRevealed = false;
            revealAnimProgress = 0f;
            revealSnowHeightThreshold = Mathf.Max(0.01f, threshold);

            transform.position = new Vector3(worldPos.x, 0f, worldPos.z);

            float currentSnowH = SnowGridManager.Instance != null
                ? SnowGridManager.Instance.GetSnowHeightAtWorldPos(transform.position)
                : 0f;

            if (currentSnowH < revealSnowHeightThreshold)
                RevealKey(playFeedback: false);
            else
                SetHiddenState();
        }

        private void SetHiddenState()
        {
            if (visualsRoot != null)
                visualsRoot.gameObject.SetActive(false);

            if (pickupTrigger != null)
                pickupTrigger.enabled = false;

            if (glowLight != null)
                glowLight.enabled = false;

            if (lightBeaconPillar != null)
                lightBeaconPillar.SetActive(false);
        }

        private void RevealKey(bool playFeedback)
        {
            if (isRevealed || isCollected)
                return;

            isRevealed = true;
            revealAnimProgress = 0f;

            if (visualsRoot != null)
            {
                visualsRoot.localPosition = Vector3.zero;
                visualsRoot.gameObject.SetActive(true);
            }

            if (pickupTrigger != null)
            {
                pickupTrigger.radius = pickupRadius;
                pickupTrigger.enabled = true;
            }

            if (glowLight != null)
                glowLight.enabled = true;

            if (lightBeaconPillar != null)
                lightBeaconPillar.SetActive(true);

            if (playFeedback)
            {
                AudioManager.Instance?.PlayKeyReveal();
                FeedbackManager.Instance?.PlayKeyRevealFeedback();
            }
        }

        private void Update()
        {
            if (isCollected)
                return;

            if (isBound && !isRevealed && SnowGridManager.Instance != null)
            {
                float snowHeight = SnowGridManager.Instance.GetSnowHeightAtWorldPos(transform.position);
                if (snowHeight < revealSnowHeightThreshold)
                {
                    RevealKey(playFeedback: true);
                    return;
                }
            }

            if (!isRevealed || visualsRoot == null)
                return;

            revealAnimProgress = Mathf.Min(1f, revealAnimProgress + Time.deltaTime * 2.5f);
            float baseH = Mathf.Lerp(0f, revealHeight, revealAnimProgress);
            float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;

            visualsRoot.localPosition = new Vector3(0f, baseH + bob, 0f);
            visualsRoot.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isRevealed || isCollected)
                return;

            bool isPlayer = other.GetComponentInParent<PlayerController>() != null;
            SnowPlowTruck truck = other.GetComponentInParent<SnowPlowTruck>();
            bool isDrivingTruck = truck != null && truck.IsPlayerDriving;

            if (!isPlayer && !isDrivingTruck)
                return;

            isCollected = true;
            SetHiddenState();

            AudioManager.Instance?.PlayKeyPickup();
            FeedbackManager.Instance?.PlayKeyPickupFeedback();

            if (GameManager.Instance != null)
                GameManager.Instance.NotifyKeyCollected();
        }
    }
}
