using UnityEngine;
using UnityEngine.InputSystem;
using CleanSnow.Core;
using CleanSnow.Snow;

namespace CleanSnow.Player
{
    /// <summary>
    /// Procedural spring-damper FPP Viewmodel controller driving FPP_WinterArms (LeftArm + RightArm)
    /// and the 5 handcrafted tools with mouse sway, figure-8 walk bob, tool swap, and multi-phase dig animations.
    /// </summary>
    public class FPPViewmodelController : MonoBehaviour
    {
        [Header("Rig & Arm Transforms")]
        [SerializeField] private Transform swayPivot;
        [SerializeField] private Transform armsRoot;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;

        [Header("Tool Objects (Origin = Grip Center)")]
        [SerializeField] private GameObject snowShovelObj;
        [SerializeField] private GameObject widePusherObj;
        [SerializeField] private GameObject snowBlowerObj;
        [SerializeField] private GameObject thermalMelterObj;

        [Header("Effects & References")]
        [SerializeField] private ParticleSystem blowerJetParticle;
        [SerializeField] private ParticleSystem melterSteamParticle;
        [SerializeField] private Light melterCoreLight;
        [SerializeField] private SnowClearerAgent clearerAgent;
        [SerializeField] private CharacterController playerCharacter;

        [Header("Sway & Walk Bob")]
        [SerializeField] private float swayPosAmount = 0.0018f;
        [SerializeField] private float swayRotAmount = 0.14f;
        [SerializeField] private float maxSwayPos = 0.035f;
        [SerializeField] private float maxSwayRot = 5.5f;
        [SerializeField] private float swaySmooth = 14f;
        [SerializeField] private float walkBobFreq = 9.5f;
        [SerializeField] private float walkBobAmp = 0.012f;

        private string activeToolId = "bare_hands";
        private Vector3 swayPos;
        private Vector3 swayRot;
        private float walkPhase;
        private float digPhase;
        private float hitstopTimer;
        private float swapDropOffset;
        private float swapDropVel;
        private float recoilZ;
        private float recoilPitch;

        private void Awake()
        {
            if (swayPivot == null)
                swayPivot = transform;
            if (clearerAgent == null)
                clearerAgent = GetComponentInParent<SnowClearerAgent>();
            if (playerCharacter == null)
                playerCharacter = GetComponentInParent<CharacterController>();
        }

        public void SetTool(string toolId)
        {
            string normalized = string.IsNullOrEmpty(toolId) ? "bare_hands" : toolId;
            if (normalized != activeToolId)
            {
                swapDropOffset = -0.26f;
                swapDropVel = 0f;
                digPhase = 0f;
                hitstopTimer = 0f;
            }
            activeToolId = normalized;

            bool useShovel = activeToolId == "snow_shovel";
            bool usePusher = activeToolId == "wide_pusher";
            bool useBlower = activeToolId == "snow_blower";
            bool useMelter = activeToolId == "thermal_melter";

            if (snowShovelObj != null) snowShovelObj.SetActive(useShovel);
            if (widePusherObj != null) widePusherObj.SetActive(usePusher);
            if (snowBlowerObj != null) snowBlowerObj.SetActive(useBlower);
            if (thermalMelterObj != null) thermalMelterObj.SetActive(useMelter);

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
            if (swayPivot == null)
                return;

            bool shopOrLocked = GameManager.Instance != null && GameManager.Instance.IsUpgradePanelOpen;
            if (swayPivot.gameObject.activeSelf == shopOrLocked)
                swayPivot.gameObject.SetActive(!shopOrLocked);
            if (shopOrLocked)
                return;

            float dt = Time.deltaTime;
            UpdateMouseSwayAndBob(dt);
            UpdateToolAndArmPoses(dt);
            UpdateEffects();
        }

        private void UpdateMouseSwayAndBob(float dt)
        {
            Vector2 look = Vector2.zero;
            if (Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
                look = Mouse.current.delta.ReadValue();

            Vector3 targetSwayPos = new Vector3(
                Mathf.Clamp(-look.x * swayPosAmount, -maxSwayPos, maxSwayPos),
                Mathf.Clamp(-look.y * swayPosAmount, -maxSwayPos, maxSwayPos),
                0f);

            Vector3 targetSwayRot = new Vector3(
                Mathf.Clamp(-look.y * swayRotAmount, -maxSwayRot, maxSwayRot),
                Mathf.Clamp(look.x * swayRotAmount, -maxSwayRot, maxSwayRot),
                Mathf.Clamp(-look.x * swayRotAmount * 0.7f, -maxSwayRot, maxSwayRot));

            swayPos = Vector3.Lerp(swayPos, targetSwayPos, dt * swaySmooth);
            swayRot = Vector3.Lerp(swayRot, targetSwayRot, dt * swaySmooth);

            // Figure-8 walk bob vs calm idle breathing
            float horizSpeed = 0f;
            if (playerCharacter != null)
            {
                Vector3 v = playerCharacter.velocity;
                horizSpeed = new Vector2(v.x, v.z).magnitude;
            }

            Vector3 bobOffset;
            if (horizSpeed > 0.35f)
            {
                walkPhase += dt * walkBobFreq * Mathf.Clamp(horizSpeed / 6.5f, 0.6f, 1.4f);
                bobOffset = new Vector3(
                    Mathf.Cos(walkPhase * 0.5f) * walkBobAmp * 0.85f,
                    Mathf.Abs(Mathf.Sin(walkPhase)) * -walkBobAmp,
                    0f);
            }
            else
            {
                float breath = Mathf.Sin(Time.time * 1.7f);
                bobOffset = new Vector3(0f, breath * 0.003f, 0f);
            }

            // Spring-damper tool swap raise
            swapDropOffset = Mathf.SmoothDamp(swapDropOffset, 0f, ref swapDropVel, 0.11f);

            swayPivot.localPosition = swayPos + bobOffset + new Vector3(0f, swapDropOffset, 0f);
            swayPivot.localRotation = Quaternion.Euler(swayRot);
        }

        private void UpdateToolAndArmPoses(float dt)
        {
            bool clearing = clearerAgent != null && clearerAgent.IsActivelyClearing;

            if (activeToolId == "snow_shovel")
                AnimateShovel(dt, clearing);
            else if (activeToolId == "wide_pusher")
                AnimatePusher(dt, clearing);
            else if (activeToolId == "snow_blower")
                AnimateBlowerOrMelter(dt, clearing, isMelter: false);
            else if (activeToolId == "thermal_melter")
                AnimateBlowerOrMelter(dt, clearing, isMelter: true);
            else
                AnimateBareHands(dt, clearing);
        }

        private void AnimateBareHands(float dt, bool clearing)
        {
            Vector3 lBasePos = new Vector3(-0.21f, -0.24f, 0.48f);
            Vector3 lBaseRot = new Vector3(-12f, 14f, -8f);
            Vector3 rBasePos = new Vector3(0.21f, -0.24f, 0.48f);
            Vector3 rBaseRot = new Vector3(-12f, -14f, 8f);

            if (clearing)
            {
                digPhase = (digPhase + dt * 1.35f) % 1f;
                Vector3 lAnim = EvaluateHandScoopOffset(digPhase, -1f, out Vector3 lRotOff);
                Vector3 rAnim = EvaluateHandScoopOffset((digPhase + 0.5f) % 1f, 1f, out Vector3 rRotOff);
                LerpArm(leftArm, lBasePos + lAnim, lBaseRot + lRotOff, dt * 16f);
                LerpArm(rightArm, rBasePos + rAnim, rBaseRot + rRotOff, dt * 16f);
            }
            else
            {
                digPhase = 0f;
                LerpArm(leftArm, lBasePos, lBaseRot, dt * 10f);
                LerpArm(rightArm, rBasePos, rBaseRot, dt * 10f);
            }
        }

        private static Vector3 EvaluateHandScoopOffset(float p, float sideSign, out Vector3 rotOff)
        {
            // 0.00-0.25: reach down-forward (anticipation)
            // 0.25-0.65: scoop inward & pull toward player
            // 0.65-1.00: lift up & settle
            if (p < 0.25f)
            {
                float t = p / 0.25f;
                rotOff = Vector3.Lerp(Vector3.zero, new Vector3(24f, -sideSign * 10f, 0f), t);
                return Vector3.Lerp(Vector3.zero, new Vector3(-sideSign * 0.02f, -0.06f, 0.14f), t);
            }
            if (p < 0.65f)
            {
                float t = (p - 0.25f) / 0.40f;
                rotOff = Vector3.Lerp(new Vector3(24f, -sideSign * 10f, 0f), new Vector3(-16f, sideSign * 18f, -sideSign * 14f), t);
                return Vector3.Lerp(new Vector3(-sideSign * 0.02f, -0.06f, 0.14f), new Vector3(-sideSign * 0.08f, -0.02f, -0.04f), t);
            }

            float r = (p - 0.65f) / 0.35f;
            rotOff = Vector3.Lerp(new Vector3(-16f, sideSign * 18f, -sideSign * 14f), Vector3.zero, r);
            return Vector3.Lerp(new Vector3(-sideSign * 0.08f, -0.02f, -0.04f), Vector3.zero, r);
        }

        private void AnimateShovel(float dt, bool clearing)
        {
            Vector3 restPos = new Vector3(0.26f, -0.24f, 0.42f);
            Vector3 restRot = new Vector3(14f, -22f, -8f);

            Vector3 animPos = Vector3.zero;
            Vector3 animRot = Vector3.zero;

            if (clearing)
            {
                if (hitstopTimer > 0f)
                {
                    hitstopTimer -= dt;
                }
                else
                {
                    float prevPhase = digPhase;
                    digPhase = (digPhase + dt * 1.45f) % 1f;
                    if (prevPhase < 0.42f && digPhase >= 0.42f)
                        hitstopTimer = 0.04f; // Crisp snow impact hitstop
                }

                if (digPhase < 0.22f)
                {
                    float t = digPhase / 0.22f;
                    animPos = Vector3.Lerp(Vector3.zero, new Vector3(0.03f, 0.04f, -0.07f), t);
                    animRot = Vector3.Lerp(Vector3.zero, new Vector3(-14f, 6f, 4f), t);
                }
                else if (digPhase < 0.45f)
                {
                    float t = (digPhase - 0.22f) / 0.23f;
                    animPos = Vector3.Lerp(new Vector3(0.03f, 0.04f, -0.07f), new Vector3(-0.04f, -0.08f, 0.14f), t);
                    animRot = Vector3.Lerp(new Vector3(-14f, 6f, 4f), new Vector3(18f, -10f, -8f), t);
                }
                else if (digPhase < 0.78f)
                {
                    float t = (digPhase - 0.45f) / 0.33f;
                    animPos = Vector3.Lerp(new Vector3(-0.04f, -0.08f, 0.14f), new Vector3(-0.09f, 0.08f, 0.02f), t);
                    animRot = Vector3.Lerp(new Vector3(18f, -10f, -8f), new Vector3(-22f, -24f, 22f), t);
                }
                else
                {
                    float t = (digPhase - 0.78f) / 0.22f;
                    animPos = Vector3.Lerp(new Vector3(-0.09f, 0.08f, 0.02f), Vector3.zero, t);
                    animRot = Vector3.Lerp(new Vector3(-22f, -24f, 22f), Vector3.zero, t);
                }
            }
            else
            {
                digPhase = 0f;
            }

            if (snowShovelObj != null)
            {
                Transform st = snowShovelObj.transform;
                float speed = clearing ? 22f : 12f;
                st.localPosition = Vector3.Lerp(st.localPosition, restPos + animPos, dt * speed);
                st.localRotation = Quaternion.Slerp(st.localRotation, Quaternion.Euler(restRot + animRot), dt * speed);

                Vector3 handleWorld = st.localPosition;
                Vector3 midShaft = handleWorld + st.localRotation * new Vector3(0f, 0f, 0.44f);
                LerpArm(rightArm, handleWorld, (restRot + animRot), dt * speed);
                LerpArm(leftArm, midShaft + new Vector3(-0.02f, -0.01f, 0f), new Vector3(10f, 28f, -18f) + animRot * 0.6f, dt * speed);
            }
        }

        private void AnimatePusher(float dt, bool clearing)
        {
            Vector3 restPos = new Vector3(0.25f, -0.19f, 0.44f);
            Vector3 restRot = new Vector3(13f, -21f, -4f);

            Vector3 animPos = Vector3.zero;
            Vector3 animRot = Vector3.zero;
            if (clearing)
            {
                digPhase = (digPhase + dt * 1.55f) % 1f;
                float thrust = Mathf.Sin(digPhase * Mathf.PI);
                animPos = new Vector3(-0.02f * thrust, -0.04f * thrust, 0.16f * thrust);
                animRot = new Vector3(10f * thrust, 0f, 0f);
            }
            else
            {
                digPhase = 0f;
            }

            if (widePusherObj != null)
            {
                Transform pt = widePusherObj.transform;
                float speed = clearing ? 18f : 12f;
                pt.localPosition = Vector3.Lerp(pt.localPosition, restPos + animPos, dt * speed);
                pt.localRotation = Quaternion.Slerp(pt.localRotation, Quaternion.Euler(restRot + animRot), dt * speed);

                Vector3 handlePos = pt.localPosition;
                Vector3 midGrip = handlePos + pt.localRotation * new Vector3(0f, 0f, 0.46f);
                LerpArm(rightArm, handlePos + new Vector3(0.05f, 0f, 0f), restRot + animRot, dt * speed);
                LerpArm(leftArm, midGrip + new Vector3(-0.03f, 0.01f, 0f), new Vector3(12f, 26f, -16f) + animRot * 0.5f, dt * speed);
            }
        }

        private void AnimateBlowerOrMelter(float dt, bool clearing, bool isMelter)
        {
            Vector3 restPos = isMelter ? new Vector3(0.28f, -0.28f, 0.50f) : new Vector3(0.29f, -0.30f, 0.53f);
            Vector3 restRot = isMelter ? new Vector3(4f, -22f, 10f) : new Vector3(5f, -24f, 14f);

            float targetRecoilZ = clearing ? -0.048f : 0f;
            float targetRecoilPitch = clearing ? -3.6f : 0f;
            recoilZ = Mathf.Lerp(recoilZ, targetRecoilZ, dt * 16f);
            recoilPitch = Mathf.Lerp(recoilPitch, targetRecoilPitch, dt * 16f);

            Vector3 rumble = clearing
                ? new Vector3(Mathf.Sin(Time.time * 42f) * 0.0045f, Mathf.Cos(Time.time * 48f) * 0.0045f, recoilZ)
                : Vector3.zero;

            GameObject activeObj = isMelter ? thermalMelterObj : snowBlowerObj;
            if (activeObj != null)
            {
                Transform tt = activeObj.transform;
                tt.localPosition = Vector3.Lerp(tt.localPosition, restPos + rumble, dt * 20f);
                tt.localRotation = Quaternion.Slerp(tt.localRotation, Quaternion.Euler(restRot + new Vector3(recoilPitch, 0f, 0f)), dt * 20f);

                Vector3 rearGrip = tt.localPosition;
                Vector3 frontGrip = isMelter
                    ? rearGrip + tt.localRotation * new Vector3(-0.08f, -0.02f, 0.24f)
                    : rearGrip + tt.localRotation * new Vector3(-0.14f, -0.02f, 0.14f);

                Vector3 frontRot = isMelter
                    ? new Vector3(8f + recoilPitch, 28f, -16f)
                    : new Vector3(8f + recoilPitch, 32f, -18f);

                LerpArm(rightArm, rearGrip, restRot + new Vector3(recoilPitch, 0f, 0f), dt * 20f);
                LerpArm(leftArm, frontGrip, frontRot, dt * 20f);
            }
        }

        private static void LerpArm(Transform arm, Vector3 pos, Vector3 euler, float t)
        {
            if (arm == null) return;
            arm.localPosition = Vector3.Lerp(arm.localPosition, pos, Mathf.Clamp01(t));
            arm.localRotation = Quaternion.Slerp(arm.localRotation, Quaternion.Euler(euler), Mathf.Clamp01(t));
        }

        private void UpdateEffects()
        {
            bool clearing = clearerAgent != null && clearerAgent.IsActivelyClearing;
            bool isBlower = activeToolId == "snow_blower";
            bool isMelter = activeToolId == "thermal_melter";

            if (blowerJetParticle != null)
            {
                if (isBlower && snowBlowerObj != null)
                {
                    blowerJetParticle.transform.position = snowBlowerObj.transform.TransformPoint(new Vector3(0f, 0.085f, 0.78f));
                    blowerJetParticle.transform.rotation = snowBlowerObj.transform.rotation;
                }
                bool emit = clearing && isBlower;
                if (emit && !blowerJetParticle.isPlaying) blowerJetParticle.Play();
                else if (!emit && blowerJetParticle.isPlaying) blowerJetParticle.Stop();
            }

            if (melterSteamParticle != null)
            {
                if (isMelter && thermalMelterObj != null)
                {
                    melterSteamParticle.transform.position = thermalMelterObj.transform.TransformPoint(new Vector3(0f, 0.095f, 0.84f));
                    melterSteamParticle.transform.rotation = thermalMelterObj.transform.rotation;
                }
                bool emit = clearing && isMelter;
                if (emit && !melterSteamParticle.isPlaying) melterSteamParticle.Play();
                else if (!emit && melterSteamParticle.isPlaying) melterSteamParticle.Stop();
            }

            if (melterCoreLight != null && isMelter)
            {
                if (thermalMelterObj != null)
                    melterCoreLight.transform.position = thermalMelterObj.transform.TransformPoint(new Vector3(0f, 0.095f, 0.85f));
                melterCoreLight.enabled = true;
                float targetIntensity = clearing ? (3.2f + 1.2f * Mathf.Abs(Mathf.Sin(Time.time * 20f))) : 1.5f;
                melterCoreLight.intensity = Mathf.Lerp(melterCoreLight.intensity, targetIntensity, Time.deltaTime * 14f);
            }
        }
    }
}
