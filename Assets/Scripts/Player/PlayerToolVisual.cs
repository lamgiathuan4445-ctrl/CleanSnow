using UnityEngine;
using CleanSnow.Snow;

namespace CleanSnow.Player
{
    /// <summary>
    /// Controls the 5 FPP tool visuals under ToolHolder/Visuals and plays distinct tool-specific animations.
    /// </summary>
    public class PlayerToolVisual : MonoBehaviour
    {
        [Header("Tool Visual Roots")]
        [SerializeField] private Transform visualsRoot;
        [SerializeField] private GameObject bareHandsVisual;
        [SerializeField] private GameObject snowShovelVisual;
        [SerializeField] private GameObject widePusherVisual;
        [SerializeField] private GameObject snowBlowerVisual;
        [SerializeField] private GameObject thermalMelterVisual;

        [Header("Effects & Links")]
        [SerializeField] private ParticleSystem blowerJetParticle;
        [SerializeField] private ParticleSystem melterSteamParticle;
        [SerializeField] private Light melterCoreLight;
        [SerializeField] private SnowClearerAgent clearerAgent;

        [Header("Animation")]
        [SerializeField] private float handRakeSpeed = 4.8f;
        [SerializeField] private float shovelSwingSpeed = 10.0f;
        [SerializeField] private float pusherPushSpeed = 7.6f;
        [SerializeField] private float blowerVibSpeed = 38f;
        [SerializeField] private float melterHumSpeed = 26f;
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

            bool useShovel = activeToolId == "snow_shovel";
            bool usePusher = activeToolId == "wide_pusher";
            bool useBlower = activeToolId == "snow_blower";
            bool useMelter = activeToolId == "thermal_melter";
            bool useHands = !useShovel && !usePusher && !useBlower && !useMelter;

            if (bareHandsVisual != null) bareHandsVisual.SetActive(useHands);
            if (snowShovelVisual != null) snowShovelVisual.SetActive(useShovel);
            if (widePusherVisual != null) widePusherVisual.SetActive(usePusher);
            if (snowBlowerVisual != null) snowBlowerVisual.SetActive(useBlower);
            if (thermalMelterVisual != null) thermalMelterVisual.SetActive(useMelter);

            if (!useBlower && blowerJetParticle != null && blowerJetParticle.isPlaying)
                blowerJetParticle.Stop();

            if (!useMelter && melterSteamParticle != null && melterSteamParticle.isPlaying)
                melterSteamParticle.Stop();

            if (melterCoreLight != null)
            {
                melterCoreLight.enabled = useMelter;
                if (useMelter) melterCoreLight.intensity = 1.6f;
            }
        }

        private void Update()
        {
            if (visualsRoot == null)
                return;

            bool clearing = clearerAgent != null && clearerAgent.IsActivelyClearing;
            bool isBlower = activeToolId == "snow_blower";
            bool isMelter = activeToolId == "thermal_melter";
            bool isPusher = activeToolId == "wide_pusher";
            bool isShovel = activeToolId == "snow_shovel";

            if (blowerJetParticle != null)
            {
                bool emitJet = clearing && isBlower;
                if (emitJet && !blowerJetParticle.isPlaying) blowerJetParticle.Play();
                else if (!emitJet && blowerJetParticle.isPlaying) blowerJetParticle.Stop();
            }

            if (melterSteamParticle != null)
            {
                bool emitSteam = clearing && isMelter;
                if (emitSteam && !melterSteamParticle.isPlaying) melterSteamParticle.Play();
                else if (!emitSteam && melterSteamParticle.isPlaying) melterSteamParticle.Stop();
            }

            if (melterCoreLight != null && isMelter)
            {
                melterCoreLight.enabled = true;
                float targetIntensity = clearing ? (3.0f + 1.2f * Mathf.Abs(Mathf.Sin(Time.time * 18f))) : 1.6f;
                melterCoreLight.intensity = Mathf.Lerp(melterCoreLight.intensity, targetIntensity, Time.deltaTime * 14f);
            }

            if (clearing && isMelter)
            {
                float humX = Mathf.Sin(Time.time * melterHumSpeed) * 0.004f;
                float humY = Mathf.Cos(Time.time * melterHumSpeed * 1.25f) * 0.004f;
                Vector3 targetPos = restLocalPos + new Vector3(humX, humY, 0.025f);
                Quaternion targetRot = restLocalRot * Quaternion.Euler(2.5f + Mathf.Sin(Time.time * 16f) * 1.2f, 0f, 0f);

                visualsRoot.localPosition = Vector3.Lerp(visualsRoot.localPosition, targetPos, Time.deltaTime * 20f);
                visualsRoot.localRotation = Quaternion.Slerp(visualsRoot.localRotation, targetRot, Time.deltaTime * 18f);
            }
            else if (clearing && isBlower)
            {
                float vibX = Mathf.Sin(Time.time * blowerVibSpeed) * 0.006f;
                float vibY = Mathf.Cos(Time.time * blowerVibSpeed * 1.3f) * 0.005f;
                Vector3 targetPos = restLocalPos + new Vector3(vibX, vibY, -0.02f);
                Quaternion targetRot = restLocalRot * Quaternion.Euler(Mathf.Sin(Time.time * 22f) * 1.6f, 0f, 0f);

                visualsRoot.localPosition = Vector3.Lerp(visualsRoot.localPosition, targetPos, Time.deltaTime * 24f);
                visualsRoot.localRotation = Quaternion.Slerp(visualsRoot.localRotation, targetRot, Time.deltaTime * 20f);
            }
            else if (clearing && isPusher)
            {
                swingPhase += Time.deltaTime * pusherPushSpeed;
                float wave = Mathf.Sin(swingPhase);
                float waveCos = Mathf.Cos(swingPhase);

                Vector3 targetPos = restLocalPos + new Vector3(waveCos * 0.025f, Mathf.Abs(waveCos) * -0.015f, Mathf.Max(0f, wave) * 0.085f);
                Quaternion targetRot = restLocalRot * Quaternion.Euler(wave * 8f, waveCos * 6.5f, 0f);

                visualsRoot.localPosition = Vector3.Lerp(visualsRoot.localPosition, targetPos, Time.deltaTime * 16f);
                visualsRoot.localRotation = Quaternion.Slerp(visualsRoot.localRotation, targetRot, Time.deltaTime * 16f);
            }
            else if (clearing && isShovel)
            {
                swingPhase += Time.deltaTime * shovelSwingSpeed;
                float wave = Mathf.Sin(swingPhase);
                float waveCos = Mathf.Cos(swingPhase);

                Vector3 targetPos = restLocalPos + new Vector3(0f, waveCos * 0.028f, Mathf.Max(0f, wave) * 0.065f);
                Quaternion targetRot = restLocalRot * Quaternion.Euler(wave * 17f, waveCos * 4.5f, 0f);

                visualsRoot.localPosition = Vector3.Lerp(visualsRoot.localPosition, targetPos, Time.deltaTime * 18f);
                visualsRoot.localRotation = Quaternion.Slerp(visualsRoot.localRotation, targetRot, Time.deltaTime * 18f);
            }
            else if (clearing)
            {
                // BareHands: slow labored hand raking cadence
                swingPhase += Time.deltaTime * handRakeSpeed;
                float wave = Mathf.Sin(swingPhase);
                float waveCos = Mathf.Cos(swingPhase);

                Vector3 targetPos = restLocalPos + new Vector3(-waveCos * 0.014f, wave * -0.025f, Mathf.Max(0f, wave) * 0.032f);
                Quaternion targetRot = restLocalRot * Quaternion.Euler(11f * wave, -waveCos * 5f, wave * 4f);

                visualsRoot.localPosition = Vector3.Lerp(visualsRoot.localPosition, targetPos, Time.deltaTime * 12f);
                visualsRoot.localRotation = Quaternion.Slerp(visualsRoot.localRotation, targetRot, Time.deltaTime * 12f);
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
