using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Splines;

public class HandView : MonoBehaviour
{
    [SerializeField] private SplineContainer splineContainer;
    private readonly List<CardViews> cards = new List<CardViews>();

    public int CardCount => cards.Count;

    public IEnumerator AddCard(CardViews cardView)
    {
        if (cardView == null) yield break;
        cards.Add(cardView);
        yield return UpdateCardPosition(0.16f);
    }

    public void RefreshLayout(float duration = 0.16f)
    {
        if (gameObject.activeInHierarchy)
        {
            StartCoroutine(UpdateCardPosition(duration));
        }
    }

    public void RefreshCardDisplays()
    {
        cards.RemoveAll(item => item == null);
        for (int i = 0; i < cards.Count; i++)
        {
            cards[i].RefreshVisualState();
        }
    }

    public bool HasAnyPlayableCard()
    {
        if (ManaManager.Instance == null) return cards.Count > 0;
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null && cards[i].Card != null && ManaManager.Instance.CanAfford(cards[i].Card.Mana))
            {
                return true;
            }
        }
        return false;
    }

    private IEnumerator UpdateCardPosition(float duration)
    {
        cards.RemoveAll(item => item == null);
        if (cards.Count == 0 || splineContainer == null) yield break;

        // Comfortable hand fan: 5 cards show titles clearly, smoothly compresses up to 10 cards
        float cardSpacing = Mathf.Min(1f / 6.5f, 0.88f / Mathf.Max(1, cards.Count));
        float firstCardPosition = 0.5f - (cards.Count - 1) * cardSpacing / 2f;
        Spline spline = splineContainer.Spline;

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] == null) continue;

            float p = Mathf.Clamp01(firstCardPosition + i * cardSpacing);
            Vector3 splinePosition = spline.EvaluatePosition(p);
            Vector3 forward = spline.EvaluateTangent(p);
            Vector3 up = spline.EvaluateUpVector(p);

            Quaternion rotation = Quaternion.LookRotation(-up, Vector3.Cross(-up, forward).normalized);
            Vector3 targetPos = splinePosition + transform.position + (0.02f * i * Vector3.back);

            cards[i].SetRestingSortingOrder(i * 2);
            cards[i].transform.DOKill();
            cards[i].transform.DOMove(targetPos, duration).SetEase(Ease.OutCubic);
            cards[i].transform.DORotate(rotation.eulerAngles, duration).SetEase(Ease.OutCubic);
            cards[i].transform.DOScale(Vector3.one * 0.5f, duration).SetEase(Ease.OutCubic);
        }

        yield return new WaitForSeconds(duration);
    }

    public void RemoveCard(CardViews cardToRemove)
    {
        if (cards.Contains(cardToRemove))
        {
            cards.Remove(cardToRemove);
            cards.RemoveAll(item => item == null);
            RefreshLayout(0.15f);
        }
    }

    public void ClearHand()
    {
        if (CardViewHoverSystem.Instance != null) CardViewHoverSystem.Instance.Hide();

        for (int i = 0; i < cards.Count; i++)
        {
            CardViews card = cards[i];
            if (card != null)
            {
                if (DeckManager.Instance != null)
                {
                    DeckManager.Instance.DiscardCard(card.Card);
                }

                // Disable collider immediately and animate card zipping to discard corner
                Collider col = card.GetComponent<Collider>();
                if (col != null) col.enabled = false;

                card.transform.DOKill();
                card.transform.DOMove(new Vector3(8.5f, -4.8f, 0f), 0.22f).SetEase(Ease.InQuad);
                card.transform.DOScale(Vector3.zero, 0.22f).OnComplete(() =>
                {
                    if (card != null) Destroy(card.gameObject);
                });
            }
        }

        cards.Clear();
    }

    public void ClearHandImmediate()
    {
        if (CardViewHoverSystem.Instance != null) CardViewHoverSystem.Instance.Hide();

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null)
            {
                cards[i].transform.DOKill();
                Destroy(cards[i].gameObject);
            }
        }

        cards.Clear();
    }
}
