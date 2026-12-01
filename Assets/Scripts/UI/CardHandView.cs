using System.Collections.Generic;
using MedicalDeck.Data;
using MedicalDeck.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MedicalDeck.UI
{
    public class CardHandView : MonoBehaviour
    {
        [SerializeField] private MatchManager match;
        [SerializeField] private DeckManager deckOverride;
        [SerializeField] private RectTransform cardContainer;
        [SerializeField] private CardView cardViewPrefab;
        [SerializeField] private float cardSpacing = 150f;
        [SerializeField] private float selectedLift = 30f;
        [SerializeField] private bool faceDown;
        [SerializeField] private Sprite cardBackSprite;
        [SerializeField] private RectTransform drawSourceAnchor;

        private readonly List<CardView> cardViews = new List<CardView>();
        private readonly HashSet<CardData> knownCards = new HashSet<CardData>();
        private CardView selectedCard;
        private bool interactable = true;
        private bool suppressClick;

        public bool Interactable => interactable;
        public bool FaceDown => faceDown;
        public RectTransform CardContainer => cardContainer;
        public bool DragInProgress { get; private set; }

        public void SetInteractable(bool value)
        {
            interactable = value;
            foreach (var view in cardViews) view.SetSelected(false);
            if (!interactable) selectedCard = null;
        }

        public CardView GetViewFor(CardData card)
        {
            foreach (var v in cardViews)
            {
                if (v != null && v.Data == card) return v;
            }
            return null;
        }

        public bool ConsumeClickSuppression()
        {
            bool s = suppressClick;
            suppressClick = false;
            return s;
        }

        public bool BeginDrag(CardView view)
        {
            if (!interactable || faceDown || match == null) return false;
            if (match.Phase != MatchPhase.PlayerTurn) return false;
            DragInProgress = true;
            selectedCard = view;
            view.SetSelected(true);
            foreach (var g in view.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            match.TrySelectCard(view.Data);
            match.HighlightValidTargets(view.Data, true);
            return true;
        }

        public void OnDragging(CardView view, PointerEventData eventData)
        {
            if (cardContainer == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(cardContainer, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                ((RectTransform)view.transform).anchoredPosition = local;
            }
        }

        public void EndDrag(CardView view, PointerEventData eventData)
        {
            DragInProgress = false;
            suppressClick = true;
            match.HighlightValidTargets(view.Data, false);

            FamilyMemberView targetView = null;
            if (eventData.pointerCurrentRaycast.gameObject != null)
            {
                targetView = eventData.pointerCurrentRaycast.gameObject.GetComponentInParent<FamilyMemberView>();
            }

            if (!view.Data.requiresTarget)
            {
                match.ConfirmPlay();
            }
            else if (targetView != null && targetView.Member != null && match.IsValidTarget(view.Data, targetView.Member))
            {
                match.SelectTarget(targetView.Member);
                match.ConfirmPlay();
            }
            else
            {
                match.CancelPendingCard();
                RebuildHand();
            }
            selectedCard = null;
        }

        public void RebuildHand()
        {
            selectedCard = null;
            for (int i = cardViews.Count - 1; i >= 0; i--) Destroy(cardViews[i].gameObject);
            cardViews.Clear();

            if (match == null || cardContainer == null || cardViewPrefab == null) return;
            var deck = deckOverride != null ? deckOverride : match.PlayerDeck;
            var hand = deck.Hand;
            int count = hand.Count;
            for (int i = 0; i < count; i++)
            {
                var view = Instantiate(cardViewPrefab, cardContainer);
                view.Bind(hand[i], match, this);
                view.SetFaceDown(faceDown, cardBackSprite);
                view.OnCardClicked += HandleCardClicked;
                cardViews.Add(view);
                Vector2 target = GetPosition(i, count, false);
                PositionCard(view, target);
                if (drawSourceAnchor != null && !knownCards.Contains(hand[i]))
                    StartCoroutine(AnimateDraw(view, target));
            }
            knownCards.Clear();
            foreach (var c in hand) knownCards.Add(c);
        }

        private void HandleCardClicked(CardView view)
        {
            if (!interactable || faceDown) return;
            if (selectedCard == view)
            {
                selectedCard = null;
                view.SetSelected(false);
                match.CancelPendingCard();
                return;
            }

            if (selectedCard != null) selectedCard.SetSelected(false);
            selectedCard = view;
            view.SetSelected(true);
            match.TrySelectCard(view.Data);
        }

        private Vector2 GetPosition(int index, int total, bool isLifted)
        {
            float step = cardSpacing;
            float startX = -step * (total - 1) / 2f;
            return new Vector2(startX + index * step, isLifted ? selectedLift : 0f);
        }

        private void PositionCard(CardView view, Vector2 position)
        {
            ((RectTransform)view.transform).anchoredPosition = position;
        }

        private System.Collections.IEnumerator AnimateDraw(CardView view, Vector2 target)
        {
            var rect = (RectTransform)view.transform;
            Vector2 start = cardContainer.InverseTransformPoint(drawSourceAnchor.position);
            float duration = 0.25f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                rect.anchoredPosition = Vector2.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            rect.anchoredPosition = target;
        }
    }
}