using UnityEngine;
using CleanSnow.Snow;

namespace CleanSnow.Player
{
    /// <summary>
    /// Controls the floating FPP tool visuals in ToolHolder/Visuals and animates scooping / blower jet motion.
    /// </summary>
    public class PlayerToolVisual : MonoBehaviour
    {
        [SerializeField] private Transform visualsRoot;
        [SerializeField] private GameObject bareHandsVisual;
        [SerializeField] private GameObject snowShovelVisual;
        [SerializeField] private GameObject snowBlowerVisual;
        [SerializeField] private ParticleSystem blowerJetParticle;
        [SerializeField] private SnowClearerAgent clearerAgent;

        [Header("Animation")]
        [SerializeField] private float scoopSwingSpeed = 11f;
        [SerializeField] private float scoopSwingAngle = 14f;
        [SerializeField] private float scoopForwardBob = 0.06f;
        [SerializeField] private float blowerVibSpeed = 38f;
        [SerializeField] private float idleBobSpeed = 2f;
        [SerializeField] private float idleBobAmount = 0.008f;

        private Vector3 restLocalPos;
        private Quaternion restLocalRot;
        private float swingPhase;
        private string activeToolId = "bare_hands";

        private void Awake()
        {
            if (visualsRoot == null)
                visualsRoot = transform;

            restLocalPos = visualsRoot.localPosition;
            restLocalRot = visualsRoot.localRotation;
        }

        public void SetTool(string toolId)
        {
            activeToolId = string.IsNullOrEmpty(toolId) ? "bare_hands" : toolId;

            bool useBlower = activeToolId == "snow_blower";
            bool useShovel = activeToolId == "snow_shovel";

            if (bareHandsVisual != null)
                bareHandsVisual.SetActive(!useShovel && !useBlower);

            if (snowShovelVisual != null)
                snowShovelVisual.SetActive(useShovel);

            if (snowBlowerVisual != null)
                snowBlowerVisual.SetActive(useBlower);

            if (!useBlower && blowerJetParticle != null && blowerJetParticle.isPlaying)
                blowerJetParticle.Stop();
        }

        private void Update()
        {
            if (visualsRoot == null)
                return;

            bool clearing = clearerAgent != null && clearerAgent.IsActivelyClearing;
            bool isBlower = activeToolId == "snow_blower";

            if (blowerJetParticle != null)
            {
                bool shouldEmit = clearing && isBlower;
                if (shouldEmit && !blowerJetParticle.isPlaying)
                    blowerJetParticle.Play();
                else if (!shouldEmit && blowerJetParticle.isPlaying)
                    blowerJetParticle.Stop();
            }

            if (clearing && isBlower)
            {
                float vibX = Mathf.Sin(Time.time * blowerVibSpeed) * 0.006f;
                float vibY = Mathf.Cos(Time.time * blowerVibSpeed * 1.3f) * 0.005f;
                Vector3 targetPos = restLocalPos + new Vector3(vibX, vibY, -0.02f);
                Quaternion targetRot = restLocalRot * Quaternion.Euler(Mathf.Sin(Time.time * 22f) * 1.6f, 0f, 0f);

                visualsRoot.localPosition = Vector3.Lerp(visualsRoot.localPosition, targetPos, Time.deltaTime * 24f);
                visualsRoot.localRotation = Quaternion.Slerp(visualsRoot.localRotation, targetRot, Time.deltaTime * 20f);
            }
            else if (clearing)
            {
                swingPhase += Time.deltaTime * scoopSwingSpeed;
                float wave = Mathf.Sin(swingPhase);
                float waveCos = Mathf.Cos(swingPhase);

                Vector3 targetPos = restLocalPos + new Vector3(0f, waveCos * 0.025f, Mathf.Max(0f, wave) * scoopForwardBob);
                Quaternion targetRot = restLocalRot * Quaternion.Euler(wave * scoopSwingAngle, waveCos * 4f, 0f);

                visualsRoot.localPosition = Vector3.Lerp(visualsRoot.localPosition, targetPos, Time.deltaTime * 16f);
                visualsRoot.localRotation = Quaternion.Slerp(visualsRoot.localRotation, targetRot, Time.deltaTime * 16f);
            }
            else
            {
                float idleOffset = Mathf.Sin(Time.time * idleBobSpeed) * idleBobAmount;
                Vector3 targetPos = restLocalPos + new Vector3(0f, idleOffset, 0f);

                visualsRoot.localPosition = Vector3.Lerp(visualsRoot.localPosition, targetPos, Time.deltaTime * 8f);
                visualsRoot.localRotation = Quaternion.Slerp(visualsRoot.localRotation, restLocalRot, Time.deltaTime * 8f);
            }
        }
    }
}
