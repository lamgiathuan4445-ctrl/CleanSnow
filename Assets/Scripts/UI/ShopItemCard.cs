using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CleanSnow.UI
{
    /// <summary>
    /// Individual Tactile Card inside the 3-column Shop grid.
    /// Animates hover zoom, purchase scale punch, and locked/unaffordable horizontal shake on visualRoot.
    /// </summary>
    public class ShopItemCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public enum ButtonVisualState
        {
            Affordable,
            Unaffordable,
            Equipped,
            EquipReady,
            Maxed,
            Locked
        }

        [Header("Card Elements")]
        [SerializeField] private RectTransform visualRoot;
        [SerializeField] private Image cardBackground;
        [SerializeField] private GameObject badgeRoot;
        [SerializeField] private TMP_Text badgeText;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Transform pipsContainer;
        [SerializeField] private Image[] pipImages;
        [SerializeField] private Button actionButton;
        [SerializeField] private Image actionButtonBg;
        [SerializeField] private Image lockIconImage;
        [SerializeField] private TMP_Text actionLabelText;

        [Header("Tactile Sprites")]
        [SerializeField] private Sprite cardNormalSprite;
        [SerializeField] private Sprite cardHoverSprite;
        [SerializeField] private Sprite cardLockedSprite;
        [SerializeField] private Sprite cardEquippedSprite;
        [SerializeField] private Sprite btnCreamSprite;
        [SerializeField] private Sprite btnGoldSprite;
        [SerializeField] private Sprite btnLockedSprite;
        [SerializeField] private Sprite btnEquippedSprite;
        [SerializeField] private Sprite pipEmptySprite;
        [SerializeField] private Sprite pipFilledSprite;

        public string ItemId { get; private set; }
        public string HoverTitle { get; private set; }
        public string HoverDescription { get; private set; }
        public Sprite HoverIcon { get; private set; }
        public Button ActionButton => actionButton;

        public event Action<ShopItemCard> OnHovered;
        public event Action<ShopItemCard> OnClicked;

        private bool isHovered;
        private ButtonVisualState currentState;
        private float punchTimer;
        private float shakeTimer;

        private const float PunchDuration = 0.18f;
        private const float ShakeDuration = 0.26f;

        private static readonly Color ColorAffordable = new Color(0.082f, 0.502f, 0.239f, 1f);   // #15803D
        private static readonly Color ColorUnaffordable = new Color(0.851f, 0.220f, 0.161f, 1f); // #D93829
        private static readonly Color ColorNavy = new Color(0.106f, 0.231f, 0.435f, 1f);         // #1B3B6F
        private static readonly Color ColorLockedText = new Color(0.32f, 0.39f, 0.49f, 1f);
        private static readonly Color ColorWhite = Color.white;

        private void Awake()
        {
            if (visualRoot == null)
                visualRoot = transform as RectTransform;

            if (actionButton != null)
            {
                actionButton.interactable = true;
                actionButton.onClick.RemoveAllListeners();
                actionButton.onClick.AddListener(HandleClick);
            }
        }

        private void OnDisable()
        {
            isHovered = false;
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
            float baseScale = isHovered ? 1.03f : 1.0f;
            float punchExtra = 0f;

            if (punchTimer > 0f)
            {
                punchTimer = Mathf.Max(0f, punchTimer - dt);
                float progress = 1f - (punchTimer / PunchDuration);
                punchExtra = Mathf.Sin(progress * Mathf.PI) * 0.09f;
            }

            float targetScale = baseScale + punchExtra;
            float current = visualRoot.localScale.x;
            float nextScale = Mathf.Lerp(current, targetScale, Mathf.Clamp01(dt * 18f));
            visualRoot.localScale = new Vector3(nextScale, nextScale, 1f);

            if (shakeTimer > 0f)
            {
                shakeTimer = Mathf.Max(0f, shakeTimer - dt);
                float damping = shakeTimer / ShakeDuration;
                float xOffset = Mathf.Sin((ShakeDuration - shakeTimer) * 52f) * 9f * damping;
                visualRoot.anchoredPosition = new Vector2(xOffset, 0f);
                if (shakeTimer <= 0f)
                    visualRoot.anchoredPosition = Vector2.zero;
            }
        }

        public void Configure(
            string itemId,
            string title,
            string hoverDesc,
            Sprite icon,
            string badgeLabel,
            int filledPips,
            int maxPips,
            string buttonText,
            ButtonVisualState buttonState)
        {
            ItemId = itemId;
            HoverTitle = title;
            HoverDescription = hoverDesc;
            HoverIcon = icon;
            currentState = buttonState;

            if (iconImage != null)
            {
                iconImage.sprite = icon;
                iconImage.enabled = icon != null;
                iconImage.color = buttonState == ButtonVisualState.Locked
                    ? new Color(0.86f, 0.89f, 0.94f, 0.80f)
                    : Color.white;
            }

            if (titleText != null)
            {
                titleText.text = title;
                titleText.color = buttonState == ButtonVisualState.Locked
                    ? new Color(0.28f, 0.36f, 0.48f, 0.88f)
                    : ColorNavy;
            }

            if (badgeRoot != null)
            {
                bool showBadge = !string.IsNullOrEmpty(badgeLabel);
                badgeRoot.SetActive(showBadge);
                if (showBadge && badgeText != null)
                    badgeText.text = badgeLabel;
            }

            UpdatePips(filledPips, maxPips);
            UpdateButtonVisual(buttonText, buttonState);
            UpdateCardBorder();
        }

        private void UpdatePips(int filledPips, int maxPips)
        {
            if (pipsContainer == null || pipImages == null)
                return;

            bool hasPips = maxPips > 0;
            pipsContainer.gameObject.SetActive(hasPips);
            if (!hasPips)
                return;

            int visibleCount = Mathf.Min(maxPips, pipImages.Length);
            for (int i = 0; i < pipImages.Length; i++)
            {
                Image pip = pipImages[i];
                if (pip == null) continue;

                bool active = i < visibleCount;
                pip.gameObject.SetActive(active);
                if (active)
                {
                    bool filled = i < filledPips;
                    pip.sprite = filled ? pipFilledSprite : pipEmptySprite;
                    pip.color = Color.white;
                }
            }
        }

        private void UpdateButtonVisual(string buttonText, ButtonVisualState state)
        {
            if (actionButton != null)
                actionButton.interactable = true;

            if (lockIconImage != null)
                lockIconImage.gameObject.SetActive(state == ButtonVisualState.Locked);

            if (actionButtonBg != null)
            {
                switch (state)
                {
                    case ButtonVisualState.Equipped:
                        actionButtonBg.sprite = btnEquippedSprite != null ? btnEquippedSprite : btnCreamSprite;
                        actionButtonBg.color = Color.white;
                        break;
                    case ButtonVisualState.EquipReady:
                        actionButtonBg.sprite = btnGoldSprite != null ? btnGoldSprite : btnCreamSprite;
                        actionButtonBg.color = Color.white;
                        break;
                    case ButtonVisualState.Locked:
                        actionButtonBg.sprite = btnLockedSprite != null ? btnLockedSprite : btnCreamSprite;
                        actionButtonBg.color = Color.white;
                        break;
                    case ButtonVisualState.Unaffordable:
                        actionButtonBg.sprite = btnCreamSprite;
                        actionButtonBg.color = new Color(1f, 1f, 1f, 0.72f);
                        break;
                    default:
                        actionButtonBg.sprite = btnCreamSprite;
                        actionButtonBg.color = Color.white;
                        break;
                }
            }

            if (actionLabelText != null)
            {
                actionLabelText.text = buttonText;
                switch (state)
                {
                    case ButtonVisualState.Affordable:
                        actionLabelText.color = ColorAffordable;
                        break;
                    case ButtonVisualState.Unaffordable:
                        actionLabelText.color = ColorUnaffordable;
                        break;
                    case ButtonVisualState.Equipped:
                        actionLabelText.color = ColorWhite;
                        break;
                    case ButtonVisualState.Locked:
                        actionLabelText.color = ColorLockedText;
                        break;
                    default:
                        actionLabelText.color = ColorNavy;
                        break;
                }
            }
        }

        private void UpdateCardBorder()
        {
            if (cardBackground == null)
                return;

            if (isHovered && cardHoverSprite != null)
                cardBackground.sprite = cardHoverSprite;
            else if (currentState == ButtonVisualState.Equipped && cardEquippedSprite != null)
                cardBackground.sprite = cardEquippedSprite;
            else if (currentState == ButtonVisualState.Locked && cardLockedSprite != null)
                cardBackground.sprite = cardLockedSprite;
            else if (cardNormalSprite != null)
                cardBackground.sprite = cardNormalSprite;

            cardBackground.color = Color.white;
        }

        public void PlayPurchasePunch()
        {
            punchTimer = PunchDuration;
        }

        public void PlayRejectShake()
        {
            shakeTimer = ShakeDuration;
        }

        public void ResetHoverState()
        {
            isHovered = false;
            UpdateCardBorder();
            if (visualRoot != null)
                visualRoot.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            UpdateCardBorder();
            OnHovered?.Invoke(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            UpdateCardBorder();
        }

        private void HandleClick()
        {
            OnHovered?.Invoke(this);
            OnClicked?.Invoke(this);
        }
    }
}
