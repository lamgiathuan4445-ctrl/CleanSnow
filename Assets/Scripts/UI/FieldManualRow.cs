using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CleanSnow.UI
{
    /// <summary>
    /// Tactile dashed-line item row on the left page of the Dual-Layer Field-Manual Menu.
    /// Highlights with a crisp 3px dark-slate ink frame when selected or hovered.
    /// </summary>
    public class FieldManualRow : MonoBehaviour, IPointerEnterHandler
    {
        [Header("Row Elements")]
        [SerializeField] private RectTransform visualRoot;
        [SerializeField] private Button rowButton;
        [SerializeField] private Image selectedFrameImage;
        [SerializeField] private Image rowFillImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text priceStatusText;
        [SerializeField] private Image dashedDividerImage;

        public string ItemId { get; private set; }
        public int RowIndex { get; private set; }

        public event Action<FieldManualRow> OnHovered;
        public event Action<FieldManualRow> OnClicked;

        private float punchTimer;
        private float shakeTimer;

        private static readonly Color ColorSelectedFill = new Color(0.980f, 0.961f, 0.902f, 1f);  // Warm highlighted paper
        private static readonly Color ColorNormalFill = new Color(0.961f, 0.941f, 0.882f, 0.0f);  // Transparent on #F5F0E1
        private static readonly Color ColorTitleInk = new Color(0.118f, 0.161f, 0.231f, 1f);      // #1E293B
        private static readonly Color ColorMutedInk = new Color(0.392f, 0.455f, 0.545f, 1f);      // #64748B
        private static readonly Color ColorAccentOrange = new Color(0.918f, 0.345f, 0.047f, 1f);  // #EA580C
        private static readonly Color ColorCyanReady = new Color(0.024f, 0.714f, 0.831f, 1f);     // #06B6D4
        private static readonly Color ColorSuccessGreen = new Color(0.082f, 0.502f, 0.239f, 1f);  // #15803D

        private void Awake()
        {
            if (visualRoot == null)
                visualRoot = transform as RectTransform;

            if (rowButton != null)
            {
                rowButton.onClick.RemoveAllListeners();
                rowButton.onClick.AddListener(() => OnClicked?.Invoke(this));
            }
        }

        private void OnDisable()
        {
            punchTimer = 0f;
            shakeTimer = 0f;
            if (visualRoot != null)
            {
                visualRoot.localScale = Vector3.one;
                visualRoot.anchoredPosition = Vector2.zero;
            }
        }

        private void Update()
        {
            if (visualRoot == null)
                return;

            float dt = Time.unscaledDeltaTime;
            if (punchTimer > 0f)
            {
                punchTimer = Mathf.Max(0f, punchTimer - dt);
                float p = 1f - (punchTimer / 0.16f);
                float s = 1f + Mathf.Sin(p * Mathf.PI) * 0.04f;
                visualRoot.localScale = new Vector3(s, s, 1f);
            }
            else if (visualRoot.localScale != Vector3.one)
            {
                visualRoot.localScale = Vector3.one;
            }

            if (shakeTimer > 0f)
            {
                shakeTimer = Mathf.Max(0f, shakeTimer - dt);
                float damp = shakeTimer / 0.24f;
                float xOff = Mathf.Sin((0.24f - shakeTimer) * 55f) * 7f * damp;
                visualRoot.anchoredPosition = new Vector2(xOff, 0f);
                if (shakeTimer <= 0f)
                    visualRoot.anchoredPosition = Vector2.zero;
            }
        }

        public void Configure(
            int index,
            string itemId,
            string title,
            Sprite icon,
            string rightStatusText,
            ShopItemCard.ButtonVisualState state,
            bool selected,
            bool showDivider)
        {
            RowIndex = index;
            ItemId = itemId;

            if (iconImage != null)
            {
                iconImage.sprite = icon;
                iconImage.enabled = icon != null;
                iconImage.color = state == ShopItemCard.ButtonVisualState.Locked
                    ? new Color(1f, 1f, 1f, 0.45f)
                    : Color.white;
            }

            if (titleText != null)
            {
                titleText.text = title;
                titleText.color = state == ShopItemCard.ButtonVisualState.Locked ? ColorMutedInk : ColorTitleInk;
            }

            if (priceStatusText != null)
            {
                priceStatusText.text = rightStatusText;
                switch (state)
                {
                    case ShopItemCard.ButtonVisualState.Equipped:
                        priceStatusText.color = ColorSuccessGreen;
                        break;
                    case ShopItemCard.ButtonVisualState.EquipReady:
                        priceStatusText.color = ColorCyanReady;
                        break;
                    case ShopItemCard.ButtonVisualState.Locked:
                        priceStatusText.color = ColorMutedInk;
                        break;
                    case ShopItemCard.ButtonVisualState.Maxed:
                        priceStatusText.color = ColorTitleInk;
                        break;
                    default:
                        priceStatusText.color = ColorAccentOrange;
                        break;
                }
            }

            if (dashedDividerImage != null)
                dashedDividerImage.gameObject.SetActive(showDivider);

            SetSelected(selected);
        }

        public void SetSelected(bool selected)
        {
            if (selectedFrameImage != null)
                selectedFrameImage.enabled = selected;
            if (rowFillImage != null)
                rowFillImage.color = selected ? ColorSelectedFill : ColorNormalFill;
        }

        public void PlayPurchasePunch() => punchTimer = 0.16f;
        public void PlayRejectShake() => shakeTimer = 0.24f;

        public void OnPointerEnter(PointerEventData eventData)
        {
            OnHovered?.Invoke(this);
        }
    }
}
