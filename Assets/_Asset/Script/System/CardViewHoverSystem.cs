using UnityEngine;
using UnityEngine.Rendering;
using DG.Tweening;

public class CardViewHoverSystem : Singelton<CardViewHoverSystem>
{
    [SerializeField] private CardViews cardViewHover;

    protected override void Awake()
    {
        base.Awake();
        if (cardViewHover != null)
        {
            // Ensure hover preview never blocks raycasts or steals mouse exit events
            Collider col = cardViewHover.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            SortingGroup sg = cardViewHover.GetComponent<SortingGroup>();
            if (sg != null) sg.sortingOrder = 95;

            cardViewHover.gameObject.SetActive(false);
        }
    }

    public void Show(Card card, Vector3 position)
    {
        if (cardViewHover == null || card == null) return;

        cardViewHover.gameObject.SetActive(true);
        cardViewHover.Setup(card);
        cardViewHover.transform.DOKill();
        cardViewHover.transform.position = position;
        cardViewHover.transform.rotation = Quaternion.identity;
        cardViewHover.transform.localScale = Vector3.one * 0.62f;
        cardViewHover.transform.DOScale(Vector3.one * 0.72f, 0.12f).SetEase(Ease.OutBack);
    }

    public void Hide()
    {
        if (cardViewHover == null) return;
        cardViewHover.transform.DOKill();
        cardViewHover.gameObject.SetActive(false);
    }
}
