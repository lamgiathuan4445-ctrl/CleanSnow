using System.Collections.Generic;
using UnityEngine;
using CleanSnow.Core;
using CleanSnow.Snow;

namespace CleanSnow.Player
{
    /// <summary>
    /// Drives diegetic tool LED bars (bag capacity / active clearing pulse) and dynamic nozzle frost
    /// accumulation via MaterialPropertyBlock on the active FPP tool viewmodels.
    /// </summary>
    public class ToolDiegeticDisplay : MonoBehaviour
    {
        [Header("Gameplay References")]
        [SerializeField] private SnowContainer snowContainer;
        [SerializeField] private SnowClearerAgent clearerAgent;
        [SerializeField] private PlayerTemperature playerTemperature;

        [Header("Diegetic LED Colors")]
        [SerializeField] private Color normalCyanColor = new Color(0.024f, 0.714f, 0.831f, 1f); // #06B6D4
        [SerializeField] private Color warnYellowColor = new Color(0.918f, 0.702f, 0.031f, 1f); // #EAB308
        [SerializeField] private Color fullOrangeColor = new Color(0.918f, 0.345f, 0.047f, 1f); // #EA580C

        [Header("Nozzle Frost Dynamics")]
        [SerializeField] private float frostBuildRate = 0.15f;
        [SerializeField] private float frostMeltRate = 0.28f;
        [SerializeField] private float warmZoneMeltRate = 0.85f;
        [SerializeField] private float maxFrostAmount = 0.78f;

        private static readonly int FillAmountId = Shader.PropertyToID("_FillAmount");
        private static readonly int FillColorId = Shader.PropertyToID("_FillColor");
        private static readonly int PulseId = Shader.PropertyToID("_Pulse");
        private static readonly int FrostAmountId = Shader.PropertyToID("_FrostAmount");

        private readonly List<Renderer> diegeticLedRenderers = new List<Renderer>(4);
        private readonly List<Renderer> bodyRenderers = new List<Renderer>(8);
        private MaterialPropertyBlock ledBlock;
        private MaterialPropertyBlock bodyBlock;
        private float currentFrost;

        private void Awake()
        {
            ledBlock = new MaterialPropertyBlock();
            bodyBlock = new MaterialPropertyBlock();

            if (snowContainer == null)
                snowContainer = GetComponentInParent<SnowContainer>();
            if (clearerAgent == null)
                clearerAgent = GetComponentInParent<SnowClearerAgent>();
            if (playerTemperature == null)
                playerTemperature = GetComponentInParent<PlayerTemperature>();

            CollectRenderers();
        }

        public void CollectRenderers()
        {
            diegeticLedRenderers.Clear();
            bodyRenderers.Clear();

            Renderer[] all = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Renderer r = all[i];
                if (r == null) continue;
                if (r.gameObject.name.Contains("DiegeticLED"))
                    diegeticLedRenderers.Add(r);
                else if (!r.gameObject.name.Contains("Particle"))
                    bodyRenderers.Add(r);
            }
        }

        private void Update()
        {
            if (diegeticLedRenderers.Count == 0 && bodyRenderers.Count == 0)
                CollectRenderers();

            float dt = Time.deltaTime;
            bool isWarm = playerTemperature != null && playerTemperature.IsInWarmZone;
            bool clearing = clearerAgent != null && clearerAgent.IsActivelyClearing;

            if (clearing && !isWarm)
                currentFrost = Mathf.Min(maxFrostAmount, currentFrost + frostBuildRate * dt);
            else if (isWarm)
                currentFrost = Mathf.Max(0f, currentFrost - warmZoneMeltRate * dt);
            else
                currentFrost = Mathf.Max(0f, currentFrost - frostMeltRate * dt);

            float fillRatio = 0f;
            if (snowContainer != null && snowContainer.MaxCapacity > 0.001f)
                fillRatio = Mathf.Clamp01(snowContainer.CurrentSnow / snowContainer.MaxCapacity);

            Color ledColor = fillRatio >= 0.95f
                ? fullOrangeColor
                : (fillRatio >= 0.70f ? warnYellowColor : normalCyanColor);
            float pulse = clearing ? (0.5f + 0.5f * Mathf.Sin(Time.time * 10f)) : 0f;

            for (int i = 0; i < diegeticLedRenderers.Count; i++)
            {
                Renderer r = diegeticLedRenderers[i];
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                r.GetPropertyBlock(ledBlock);
                ledBlock.SetFloat(FillAmountId, fillRatio);
                ledBlock.SetColor(FillColorId, ledColor);
                ledBlock.SetFloat(PulseId, pulse);
                r.SetPropertyBlock(ledBlock);
            }

            for (int i = 0; i < bodyRenderers.Count; i++)
            {
                Renderer r = bodyRenderers[i];
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                r.GetPropertyBlock(bodyBlock);
                bodyBlock.SetFloat(FrostAmountId, currentFrost);
                r.SetPropertyBlock(bodyBlock);
            }
        }
    }
}
