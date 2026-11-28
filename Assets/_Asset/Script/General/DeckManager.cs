using System;
using System.Collections.Generic;
using UnityEngine;

public class DeckManager : Singelton<DeckManager>
{
    [Header("Deck Setup")]
    [SerializeField] private List<CardData> startingDeckData;

    [Header("References")]
    [SerializeField] private HandView handView;

    [Header("Hand Settings")]
    public int maxHandSize = 10;

    // Permanent deck for the entire Endless run (grows when player drafts reward cards!)
    private readonly List<CardData> masterDeck = new List<CardData>();

    // Live combat piles
    private readonly List<Card> drawPile = new List<Card>();
    private readonly List<Card> hand = new List<Card>();
    private readonly List<Card> discardPile = new List<Card>();
    private readonly List<Card> exhaustPile = new List<Card>();

    public IReadOnlyList<CardData> MasterDeck => masterDeck;
    public int DrawCount => drawPile.Count;
    public int HandCount => hand.Count;
    public int DiscardCount => discardPile.Count;
    public int ExhaustCount => exhaustPile.Count;
    public int MasterDeckCount => masterDeck.Count;

    public event Action OnPilesChanged;

    protected override void Awake()
    {
        base.Awake();
        // Override buggy serialized maxHandSize=3 in lvl1.unity
        if (maxHandSize < 10) maxHandSize = 10;
        if (handView == null) handView = FindAnyObjectByType<HandView>();
    }

    public void StartNewRun(List<CardData> customStarterDeck = null)
    {
        masterDeck.Clear();

        List<CardData> source = (customStarterDeck != null && customStarterDeck.Count > 0)
            ? customStarterDeck
            : startingDeckData;

        if (source != null)
        {
            for (int i = 0; i < source.Count; i++)
            {
                if (source[i] != null) masterDeck.Add(source[i]);
            }
        }

        PrepareCombatDeck();
    }

    public void AddCardToMasterDeck(CardData newCard)
    {
        if (newCard == null) return;
        masterDeck.Add(newCard);
        OnPilesChanged?.Invoke();
    }

    /// <summary>
    /// Resets draw/hand/discard/exhaust piles from masterDeck for a fresh floor combat.
    /// </summary>
    public void PrepareCombatDeck()
    {
        if (handView == null) handView = FindAnyObjectByType<HandView>();
        if (handView != null) handView.ClearHandImmediate();

        drawPile.Clear();
        hand.Clear();
        discardPile.Clear();
        exhaustPile.Clear();

        if (masterDeck.Count == 0 && startingDeckData != null)
        {
            for (int i = 0; i < startingDeckData.Count; i++)
            {
                if (startingDeckData[i] != null) masterDeck.Add(startingDeckData[i]);
            }
        }

        for (int i = 0; i < masterDeck.Count; i++)
        {
            if (masterDeck[i] != null) drawPile.Add(new Card(masterDeck[i]));
        }

        ShuffleDeck(drawPile);
        OnPilesChanged?.Invoke();
    }

    public void DrawCards(int amount)
    {
        if (handView == null) handView = FindAnyObjectByType<HandView>();
        if (CardViewCreator.Instance == null || handView == null) return;

        bool drewAny = false;

        for (int i = 0; i < amount; i++)
        {
            if (drawPile.Count == 0)
            {
                if (discardPile.Count == 0) break;
                ReshuffleDiscardIntoDraw();
            }

            Card drawnCard = drawPile[0];
            drawPile.RemoveAt(0);

            if (hand.Count >= maxHandSize)
            {
                discardPile.Add(drawnCard);
                continue;
            }

            hand.Add(drawnCard);
            drewAny = true;

            Vector3 spawnOrigin = new Vector3(-8.2f, -4.5f, 0f);
            CardViews newCardView = CardViewCreator.Instance.CreateCardView(drawnCard, spawnOrigin, Quaternion.identity);
            StartCoroutine(handView.AddCard(newCardView));
        }

        if (drewAny && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("card_draw");
        }

        OnPilesChanged?.Invoke();
    }

    private void ReshuffleDiscardIntoDraw()
    {
        drawPile.AddRange(discardPile);
        discardPile.Clear();
        ShuffleDeck(drawPile);
    }

    private void ShuffleDeck(List<Card> deckToShuffle)
    {
        for (int i = 0; i < deckToShuffle.Count; i++)
        {
            int randomIndex = UnityEngine.Random.Range(i, deckToShuffle.Count);
            Card temp = deckToShuffle[i];
            deckToShuffle[i] = deckToShuffle[randomIndex];
            deckToShuffle[randomIndex] = temp;
        }
    }

    public void DiscardCard(Card cardToDiscard)
    {
        if (cardToDiscard == null) return;
        if (hand.Contains(cardToDiscard))
        {
            hand.Remove(cardToDiscard);
            discardPile.Add(cardToDiscard);
            OnPilesChanged?.Invoke();
        }
    }

    public void ExhaustCard(Card cardToExhaust)
    {
        if (cardToExhaust == null) return;
        if (hand.Contains(cardToExhaust))
        {
            hand.Remove(cardToExhaust);
            exhaustPile.Add(cardToExhaust);
            OnPilesChanged?.Invoke();
        }
    }
}
