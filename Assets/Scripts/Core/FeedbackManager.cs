using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CleanSnow.Core
{
    /// <summary>
    /// Handles FPP camera micro-shake and unscaled PunchScale feedback without drifting baseline scales.
    /// </summary>
    public class FeedbackManager : MonoBehaviour
    {
        public static FeedbackManager Instance { get; private set; }

        [Header("Targets")]
        [SerializeField] private Transform shakeCameraTransform;
        [SerializeField] private Transform toolHolderTransform;

        [Header("Shake Tuning")]
        [SerializeField] private float scoopBreakShakeAmp = 0.022f;
        [SerializeField] private float toolUnlockShakeAmp = 0.032f;
        [SerializeField] private float keyRevealShakeAmp = 0.038f;
        [SerializeField] private float victoryShakeAmp = 0.045f;
        [SerializeField] private float shakeFrequency = 28f;

        private struct PunchState
        {
            public Coroutine routine;
            public Vector3 baseScale;
        }

        private readonly Dictionary<Transform, PunchState> activePunches = new Dictionary<Transform, PunchState>();
        private Vector3 cameraBaseLocalPos;
        private bool hasCameraBasePos;
        private float shakeTimer;
        private float shakeDuration;
        private float shakeAmplitude;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            if (shakeCameraTransform == null && Camera.main != null)
                shakeCameraTransform = Camera.main.transform;

            if (shakeCameraTransform != null)
            {
                cameraBaseLocalPos = shakeCameraTransform.localPosition;
                hasCameraBasePos = true;
            }
        }

        private void LateUpdate()
        {
            if (!hasCameraBasePos || shakeCameraTransform == null)
                return;

            if (shakeTimer > 0f)
            {
                shakeTimer = Mathf.Max(0f, shakeTimer - Time.unscaledDeltaTime);
                float t = shakeDuration > 0f ? shakeTimer / shakeDuration : 0f;
                float currentAmp = shakeAmplitude * t;

                float phase = Time.unscaledTime * shakeFrequency;
                Vector3 offset = new Vector3(
                    Mathf.Sin(phase * 1.13f) * currentAmp,
                    Mathf.Cos(phase * 1.37f) * currentAmp * 0.85f,
                    0f);

                shakeCameraTransform.localPosition = cameraBaseLocalPos + offset;
            }
            else if ((shakeCameraTransform.localPosition - cameraBaseLocalPos).sqrMagnitude > 0.000001f)
            {
                shakeCameraTransform.localPosition = cameraBaseLocalPos;
            }
        }

        public void PlayCameraShake(float amplitude, float duration)
        {
            if (amplitude <= 0f || duration <= 0f)
                return;

            if (shakeTimer <= 0f || amplitude >= shakeAmplitude)
            {
                shakeAmplitude = amplitude;
                shakeDuration = duration;
                shakeTimer = duration;
            }
        }

        public void PlaySnowBreakFeedback(int layerTier)
        {
            float scale = layerTier >= 3 ? 1.25f : 1.0f;
            PlayCameraShake(scoopBreakShakeAmp * scale, 0.14f);
        }

        public void PlayToolUnlockFeedback()
        {
            PlayCameraShake(toolUnlockShakeAmp, 0.20f);
            if (toolHolderTransform != null)
                PunchScale(toolHolderTransform, 1.18f, 0.22f);
        }

        public void PlayKeyRevealFeedback()
        {
            PlayCameraShake(keyRevealShakeAmp, 0.24f);
        }

        public void PlayKeyPickupFeedback()
        {
            PlayCameraShake(keyRevealShakeAmp, 0.20f);
        }

        public void PlayVictoryFeedback()
        {
            PlayCameraShake(victoryShakeAmp, 0.30f);
        }

        public void PunchScale(Transform target, float multiplier = 1.18f, float duration = 0.18f)
        {
            if (target == null || !gameObject.activeInHierarchy)
                return;

            Vector3 baseScale = target.localScale;
            if (activePunches.TryGetValue(target, out PunchState existing))
            {
                if (existing.routine != null)
                    StopCoroutine(existing.routine);
                baseScale = existing.baseScale;
                target.localScale = baseScale;
            }

            Coroutine routine = StartCoroutine(PunchCoroutine(target, baseScale, multiplier, Mathf.Max(0.05f, duration)));
            activePunches[target] = new PunchState { routine = routine, baseScale = baseScale };
        }

        private IEnumerator PunchCoroutine(Transform target, Vector3 baseScale, float multiplier, float duration)
        {
            float half = duration * 0.45f;
            float elapsed = 0f;

            while (elapsed < half)
            {
                if (target == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / half);
                float eased = 1f - Mathf.Pow(1f - t, 3f); // OutCubic
                target.localScale = Vector3.LerpUnclamped(baseScale, baseScale * multiplier, eased);
                yield return null;
            }

            float settleDur = Mathf.Max(0.04f, duration - half);
            elapsed = 0f;
            while (elapsed < settleDur)
            {
                if (target == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / settleDur);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                target.localScale = Vector3.LerpUnclamped(baseScale * multiplier, baseScale, eased);
                yield return null;
            }

            if (target != null)
            {
                target.localScale = baseScale;
                activePunches.Remove(target);
            }
        }
    }
}
