using UnityEngine;
using CleanSnow.Player;

namespace CleanSnow.Core
{
    /// <summary>
    /// Keeps the Arctic ambient snowfall particle emitter centered above the active player camera.
    /// Particles falling into the warehouse's SnowCullBox trigger collider are culled automatically.
    /// </summary>
    public class ArcticSnowfallController : MonoBehaviour
    {
        [SerializeField] private Transform followTarget;
        [SerializeField] private float heightAboveTarget = 11.5f;
        [SerializeField] private ParticleSystem snowfallParticles;

        private void Start()
        {
            if (followTarget == null)
            {
                var player = FindFirstObjectByType<PlayerController>();
                if (player != null)
                    followTarget = player.transform;
                else if (Camera.main != null)
                    followTarget = Camera.main.transform;
            }

            if (snowfallParticles == null)
                snowfallParticles = GetComponent<ParticleSystem>();

            SnapToTarget();

            if (snowfallParticles != null && !snowfallParticles.isPlaying)
                snowfallParticles.Play();
        }

        private void LateUpdate()
        {
            SnapToTarget();
        }

        private void SnapToTarget()
        {
            Transform target = Camera.main != null ? Camera.main.transform : followTarget;
            if (target == null)
                return;

            Vector3 tPos = target.position;
            transform.position = new Vector3(tPos.x, heightAboveTarget, tPos.z);
        }
    }
}
