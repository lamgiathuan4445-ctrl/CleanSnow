using System;
using UnityEngine;

namespace CleanSnow.Snow
{
    /// <summary>
    /// Animates a small snow chunk along a parabolic arc toward a target transform.
    /// </summary>
    public class SnowFlyEffect : MonoBehaviour
    {
        private Vector3 startPos;
        private Transform targetTransform;
        private Vector3 fallbackTargetPos;
        private float duration;
        private float arcHeight;
        private float elapsed;
        private bool isPlaying;
        private Action<SnowFlyEffect> onCompleted;
        private Vector3 initialScale = Vector3.one;

        private void Awake()
        {
            initialScale = transform.localScale;
        }

        public void Launch(Vector3 fromWorldPos, Transform target, float flyDuration, float height, Action<SnowFlyEffect> onComplete)
        {
            startPos = fromWorldPos;
            targetTransform = target;
            fallbackTargetPos = target != null ? target.position : fromWorldPos + Vector3.up;
            duration = Mathf.Max(0.08f, flyDuration);
            arcHeight = height;
            elapsed = 0f;
            onCompleted = onComplete;
            isPlaying = true;

            transform.position = startPos;
            transform.localScale = initialScale;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!isPlaying)
                return;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            Vector3 endPos = targetTransform != null ? targetTransform.position : fallbackTargetPos;
            Vector3 pos = Vector3.Lerp(startPos, endPos, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;
            transform.position = pos;

            float scaleFactor = t < 0.7f ? 1f : Mathf.Lerp(1f, 0.25f, (t - 0.7f) / 0.3f);
            transform.localScale = initialScale * scaleFactor;

            if (t >= 1f)
            {
                isPlaying = false;
                gameObject.SetActive(false);
                onCompleted?.Invoke(this);
            }
        }
    }
}
