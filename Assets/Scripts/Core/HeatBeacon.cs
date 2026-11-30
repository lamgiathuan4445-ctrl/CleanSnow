using CleanSnow.Snow;
using UnityEngine;

namespace CleanSnow.Core
{
    /// <summary>
    /// Portable outdoor Arctic heater beacon placed by the player ([F]).
    /// Provides a 5m WarmZoneTrigger radius, warm firelight flicker, and settles with snow height underneath.
    /// </summary>
    [RequireComponent(typeof(SphereCollider), typeof(WarmZoneTrigger))]
    public class HeatBeacon : MonoBehaviour
    {
        [SerializeField] private float warmRadius = 5.0f;
        [SerializeField] private Light beaconLight;
        [SerializeField] private ParticleSystem warmthParticles;
        [SerializeField] private Transform radiusRingTransform;
        [SerializeField] private float baseLightIntensity = 6.5f;
        [SerializeField] private float flickerAmplitude = 0.55f;

        private SphereCollider triggerSphere;

        public float WarmRadius => warmRadius;

        private void Awake()
        {
            triggerSphere = GetComponent<SphereCollider>();
            if (triggerSphere != null)
            {
                triggerSphere.isTrigger = true;
                triggerSphere.radius = warmRadius;
                triggerSphere.center = Vector3.up * 0.9f;
            }

            if (radiusRingTransform != null)
                radiusRingTransform.localScale = new Vector3(warmRadius, 1f, warmRadius);

            if (beaconLight == null)
                beaconLight = GetComponentInChildren<Light>(true);

            if (warmthParticles == null)
                warmthParticles = GetComponentInChildren<ParticleSystem>(true);
        }

        private void Start()
        {
            if (warmthParticles != null && !warmthParticles.isPlaying)
                warmthParticles.Play();
        }

        private void Update()
        {
            if (beaconLight != null)
            {
                float wave = Mathf.Sin(Time.time * 7.3f) * 0.6f + Mathf.Cos(Time.time * 13.1f) * 0.4f;
                beaconLight.intensity = Mathf.Max(1.5f, baseLightIntensity + wave * flickerAmplitude);
            }

            // Gently settle onto remaining snow/ground beneath if snow under the post is dug away.
            if (SnowGridManager.Instance != null)
            {
                float targetY = Mathf.Max(0f, SnowGridManager.Instance.GetSupportYAtWorldPos(transform.position, 0.12f));
                Vector3 pos = transform.position;
                if (Mathf.Abs(pos.y - targetY) > 0.01f)
                {
                    pos.y = Mathf.MoveTowards(pos.y, targetY, Time.deltaTime * 4.0f);
                    transform.position = pos;
                }
            }
        }
    }
}
