using System.Collections.Generic;
using UnityEngine;

namespace CleanSnow.Snow
{
    /// <summary>
    /// Lightweight object pool for flying snow chunks and snow burst particles.
    /// </summary>
    public class SnowFlyEffectPool : MonoBehaviour
    {
        public static SnowFlyEffectPool Instance { get; private set; }

        [SerializeField] private SnowFlyEffect chunkPrefab;
        [SerializeField] private int prewarmCount = 40;
        [SerializeField] private ParticleSystem sharedSnowBurstParticle;

        private readonly Queue<SnowFlyEffect> pool = new Queue<SnowFlyEffect>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Prewarm();
        }

        private void Prewarm()
        {
            if (chunkPrefab == null)
                return;

            for (int i = 0; i < prewarmCount; i++)
            {
                SnowFlyEffect instance = Instantiate(chunkPrefab, transform);
                instance.gameObject.SetActive(false);
                pool.Enqueue(instance);
            }
        }

        public void SpawnFlyChunk(Vector3 fromWorldPos, Transform target, float duration = 0.28f, float arcHeight = 0.45f)
        {
            if (chunkPrefab == null || target == null)
                return;

            SnowFlyEffect chunk = pool.Count > 0 ? pool.Dequeue() : Instantiate(chunkPrefab, transform);
            chunk.Launch(fromWorldPos, target, duration, arcHeight, ReturnToPool);
        }

        public void PlaySnowBurst(Vector3 worldPos, int count = 5)
        {
            if (sharedSnowBurstParticle == null)
                return;

            sharedSnowBurstParticle.transform.position = worldPos + Vector3.up * 0.2f;
            sharedSnowBurstParticle.Emit(count);
        }

        private void ReturnToPool(SnowFlyEffect chunk)
        {
            if (chunk != null)
                pool.Enqueue(chunk);
        }
    }
}
