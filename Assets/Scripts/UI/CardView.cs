using MedicalDeck.Data;
using MedicalDeck.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MedicalDeck.UI
{
    public class CardView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("Card Front")]
        [SerializeField] private Text cardNameText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text costText;
        [SerializeField] private Image artImage;     // leave blank — artist fills this
        [SerializeField] private Image frameImage;   // leave blank — artist fills this
        [SerializeField] private Image cardBackImage; // card back shown when face-down; art left blank for artist

        [Header("Selection")]
        [SerializeField] private GameObject selectionHighlight;
        [SerializeField] private Button cardButton;

        private CardData data;
        public CardData Data => data;

        private MatchManager match;
        private CardHandView handView;
        private bool faceDown;

        public event System.Action<CardView> OnCardClicked;

        private void Awake()
        {
            if (cardButton == null) cardButton = GetComponent<Button>();
            cardButton.onClick.AddListener(HandleClick);
            if (artImage != null) artImage.preserveAspect = true;
        }

        public void Bind(CardData cardData, MatchManager matchRef, CardHandView hand)
        {
            data = cardData;
            match = matchRef;
            handView = hand;
            Refresh();
        }

        public void SetFaceDown(bool down, Sprite backSprite)
        {
            faceDown = down;
            if (down && backSprite != null && cardBackImage != null) cardBackImage.sprite = backSprite;
            ApplyFace();
        }

        private void ApplyFace()
        {
            if (cardBackImage != null) cardBackImage.gameObject.SetActive(faceDown);
            if (cardNameText != null) cardNameText.gameObject.SetActive(!faceDown);
            if (descriptionText != null) descriptionText.gameObject.SetActive(!faceDown);
            if (artImage != null) artImage.gameObject.SetActive(!faceDown);
        }

        public void Refresh()
        {
            if (data == null) return;
            if (cardNameText != null) cardNameText.text = data.cardName;
            if (descriptionText != null) descriptionText.text = data.description;
            if (artImage != null) artImage.sprite = data.cardArt;
            ApplyFace();
            SetSelected(false);
        }

        public void SetSelected(bool selected)
        {
            if (selectionHighlight != null) selectionHighlight.SetActive(selected);
        }

        private void HandleClick()
        {
            if (handView != null && !handView.Interactable) return;
            if (handView != null && handView.ConsumeClickSuppression()) return;
            OnCardClicked?.Invoke(this);
        }

        private Vector2 pressPosition;

        public void OnBeginDrag(PointerEventData eventData)
        {
            pressPosition = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (handView == null || !handView.Interactable || handView.FaceDown) return;
            if (!handView.DragInProgress)
            {
                if (Vector2.Distance(pressPosition, eventData.position) < 8f) return;
                if (!handView.BeginDrag(this)) return;
                transform.SetAsLastSibling();
            }
            handView.OnDragging(this, eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (handView != null && handView.DragInProgress) handView.EndDrag(this, eventData);
        }
    }
}