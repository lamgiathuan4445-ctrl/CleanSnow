using UnityEngine;

namespace CleanSnow.Player
{
    /// <summary>
    /// Ground ring placed at the crosshair raycast hit point to visualize clearing radius.
    /// </summary>
    public class ClearingRangeIndicator : MonoBehaviour
    {
        [SerializeField] private Transform visualsRoot;
        [SerializeField] private Renderer ringRenderer;
        [SerializeField] private float heightOffset = 0.03f;
        [SerializeField] private Color readyColor = new Color(0.22f, 0.74f, 0.97f, 0.72f);
        [SerializeField] private Color blowerReadyColor = new Color(0.40f, 0.92f, 1.00f, 0.80f);
        [SerializeField] private Color thermalReadyColor = new Color(1.00f, 0.48f, 0.14f, 0.85f);
        [SerializeField] private Color fullBagColor = new Color(0.98f, 0.45f, 0.09f, 0.72f);

        private MaterialPropertyBlock propBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            if (visualsRoot == null && transform.childCount > 0)
                visualsRoot = transform.GetChild(0);

            if (ringRenderer == null && visualsRoot != null)
                ringRenderer = visualsRoot.GetComponentInChildren<Renderer>();

            propBlock = new MaterialPropertyBlock();
        }

        public void SetRadius(float radius)
        {
            if (visualsRoot == null)
                return;

            float r = Mathf.Max(0.2f, radius);
            visualsRoot.localScale = new Vector3(r, 1f, r);
        }

        public void UpdatePose(Vector3 worldHitPoint, bool visible, bool isBagFull, bool isBlowerActive = false, bool isThermalActive = false)
        {
            UpdatePose(worldHitPoint, Vector3.up, visible, isBagFull, isBlowerActive, isThermalActive);
        }

        public void UpdatePose(Vector3 worldHitPoint, Vector3 surfaceNormal, bool visible, bool isBagFull, bool isBlowerActive = false, bool isThermalActive = false)
        {
            Vector3 up = surfaceNormal.sqrMagnitude > 0.001f ? surfaceNormal.normalized : Vector3.up;
            transform.position = worldHitPoint + up * heightOffset;
            transform.rotation = Quaternion.FromToRotation(Vector3.up, up);
            SetVisible(visible);

            if (visible && ringRenderer != null)
            {
                if (propBlock == null)
                    propBlock = new MaterialPropertyBlock();

                Color targetColor = isBagFull
                    ? fullBagColor
                    : (isThermalActive ? thermalReadyColor : (isBlowerActive ? blowerReadyColor : readyColor));

                ringRenderer.GetPropertyBlock(propBlock);
                propBlock.SetColor(BaseColorId, targetColor);
                propBlock.SetColor(ColorId, targetColor);
                ringRenderer.SetPropertyBlock(propBlock);
            }
        }

        public void SetVisible(bool visible)
        {
            if (visualsRoot != null && visualsRoot.gameObject.activeSelf != visible)
                visualsRoot.gameObject.SetActive(visible);
        }
    }
}
