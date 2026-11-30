using UnityEngine;

namespace CleanSnow.Upgrades
{
    /// <summary>
    /// ScriptableObject describing a snow-clearing tool and its base stats.
    /// </summary>
    [CreateAssetMenu(fileName = "ToolData", menuName = "CleanSnow/Tool Data")]
    public class ToolData : ScriptableObject
    {
        public string toolId = "bare_hands";
        public string displayNameVi = "Tay không";
        [TextArea(2, 3)] public string descriptionVi = string.Empty;
        public Sprite icon;
        public float baseRadius = 0.75f;
        public float baseClearSpeed = 0.65f;
        public float reachDistance = 2.8f;
        public float falloffExponent = 2.4f;
        public float flyEffectInterval = 0.22f;
        public int burstParticleCount = 2;
        public int unlockCost = 0;
        public string clearingShape = "Circle";
    }
}
