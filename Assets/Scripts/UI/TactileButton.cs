using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CleanSnow.UI
{
    /// <summary>
    /// Mechanical tactile button feel: depresses button content downward by ~3px on pointer down
    /// so the face sinks into its dark navy bottom ledge, then springs back cleanly on release.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class TactileButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private float pressDepth = 3.5f;
        [SerializeField] private float animSpeed = 28f;

        private bool isPressed;
        private float currentOffset;
        private RectTransform[] childTargets;
        private Vector2[] restPositions;

        private void Awake()
        {
            CacheChildren();
        }

        private void OnDisable()
        {
            isPressed = false;
            ApplyOffset(0f);
        }

        private void CacheChildren()
        {
            int count = transform.childCount;
            childTargets = new RectTransform[count];
            restPositions = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                RectTransform rt = transform.GetChild(i) as RectTransform;
                childTargets[i] = rt;
                if (rt != null)
                    restPositions[i] = rt.anchoredPosition;
            }
        }

        private void Update()
        {
            float target = isPressed ? -pressDepth : 0f;
            if (Mathf.Abs(currentOffset - target) > 0.02f)
            {
                currentOffset = Mathf.Lerp(currentOffset, target, Mathf.Clamp01(Time.unscaledDeltaTime * animSpeed));
                ApplyOffset(currentOffset);
            }
        }

        private void ApplyOffset(float offsetY)
        {
            currentOffset = offsetY;
            if (childTargets == null)
                return;

            for (int i = 0; i < childTargets.Length; i++)
            {
                RectTransform rt = childTargets[i];
                if (rt != null)
                    rt.anchoredPosition = restPositions[i] + new Vector2(0f, offsetY);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
                return;
            isPressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isPressed = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isPressed = false;
        }
    }
}
