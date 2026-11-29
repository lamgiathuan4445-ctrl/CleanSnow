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
        public float baseRadius = 1.4f;
        public float baseClearSpeed = 1.8f;
        public int unlockCost = 0;
        public string clearingShape = "Circle";
    }
}
