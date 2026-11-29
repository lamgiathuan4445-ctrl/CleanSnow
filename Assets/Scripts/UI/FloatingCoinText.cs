using System;
using TMPro;
using UnityEngine;

namespace CleanSnow.UI
{
    /// <summary>
    /// World-space floating "+Coins" text spawned at MeltingStation when converting snow to coins.
    /// </summary>
    public class FloatingCoinText : MonoBehaviour
    {
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private float riseDistance = 1.15f;
        [SerializeField] private float duration = 0.85f;

        private Vector3 startPos;
        private Vector3 baseScale = Vector3.one;
        private Color baseColor = new Color(0.98f, 0.80f, 0.08f, 1f);
        private float elapsed;
        private bool isPlaying;
        private Action<FloatingCoinText> onComplete;

        private void Awake()
        {
            if (labelText == null)
                labelText = GetComponentInChildren<TMP_Text>();

            baseScale = transform.localScale;
            if (labelText != null)
                baseColor = labelText.color;
        }

        public void Launch(Vector3 worldPos, int coinsAmount, Action<FloatingCoinText> onFinished)
        {
            startPos = worldPos;
            elapsed = 0f;
            onComplete = onFinished;
            isPlaying = true;

            transform.position = startPos;
            transform.localScale = baseScale * 0.6f;

            if (labelText != null)
            {
                labelText.text = $"+{coinsAmount} Xu";
                labelText.color = baseColor;
            }

            FaceCamera();
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!isPlaying)
                return;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));

            // Rise with OutCubic ease
            float riseEase = 1f - Mathf.Pow(1f - t, 3f);
            transform.position = startPos + Vector3.up * (riseDistance * riseEase);

            // Pop scale 0.6 -> 1.15 -> 1.0
            float scaleMul = t < 0.25f
                ? Mathf.Lerp(0.6f, 1.15f, t / 0.25f)
                : Mathf.Lerp(1.15f, 1.0f, (t - 0.25f) / 0.75f);
            transform.localScale = baseScale * scaleMul;

            // Fade out in last 35%
            if (labelText != null)
            {
                float alpha = t < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f);
                Color c = baseColor;
                c.a = baseColor.a * alpha;
                labelText.color = c;
            }

            FaceCamera();

            if (t >= 1f)
            {
                isPlaying = false;
                gameObject.SetActive(false);
                onComplete?.Invoke(this);
            }
        }

        private void FaceCamera()
        {
            Camera cam = Camera.main;
            if (cam != null)
                transform.rotation = cam.transform.rotation;
        }
    }
}
