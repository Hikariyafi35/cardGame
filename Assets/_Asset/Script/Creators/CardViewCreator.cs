using DG.Tweening;
using UnityEngine;

public class CardViewCreator : Singelton<CardViewCreator>
{
    [SerializeField] private CardViews cardViewsPrefabs;

    public CardViews CreateCardView(Card card, Vector3 position, Quaternion rotation)
    {
        CardViews cardViews = Instantiate(cardViewsPrefabs, position, rotation);
        cardViews.transform.localScale = Vector3.zero;
        cardViews.transform.DOScale(Vector3.one * 0.5f, 0.16f).SetEase(Ease.OutBack);
        cardViews.Setup(card);
        return cardViews;
    }
}
