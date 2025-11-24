using System;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;
using Unity.Netcode;

public class HandManager : NetworkBehaviour
{
    public static HandManager Instance { get; private set; }
    public Logger logger;
    public GameObject cradPrefab;
    public Transform handScrollContentTransform;
    public Transform playerScrollContentTransform;
    public Transform opponentScrollContentTransform;
    public DeckData deckDataSO;
    public int Score;

    public ulong PlayerIndex;
   
    
    [SerializeField]private int initalCardsInHand = 3;
    [SerializeField]private int maxCardsInDeck = 12;
    
    // private variables
    public Card currentSelectedCard;
    private List<Card> deck;
    private List<GameObject> instantiatedCards = new List<GameObject>();
    public List<GameObject> playerRevealedCards = new List<GameObject>();
    public List<GameObject> opponentRevealedCards = new List<GameObject>();

    private Dictionary<int, List<int>> playerCardData = new Dictionary<int, List<int>>();

    private HashSet<int> displayedOpponentCardIds = new HashSet<int>();

    // events
    public event Action<int> PlayerDeckGenerated;
    public event Action<int> PlayerDeckUpdated;
    public event Action<bool> SelectedCardChanged;
    public event Action<int> PlayerScoreChanged;
    public event Action<int> OpponentScoreChanged;
    


    void Start()
    {
        
        PlayerDeckGenerated += DisplayPlayrHand;
        GameManager.Instance.OnGameStateEventReceived += HandleGameStateChanged;
    }
    void Awake()
    {
        if(Instance == null)
        {
            Instance = this;
            
        }
        else
        {
            Destroy(this.gameObject);
        }
        deck = new List<Card>();

        
    }
    void Update()
    {
        foreach(var player in playerCardData)
        {
            if(player.Value != null)
                logger.Log($"Player card {player.Key} ");
        }
    }

    public void DisplayPlayrHand(int count)
    {
        if(handScrollContentTransform == null)
        {
            logger.Log("Hand Scroll Content Transform is not assigned.");
            return;
        }
        for (int i = 0; i < count; i++)
        {
            
            GameObject cardGo = Instantiate(cradPrefab, handScrollContentTransform);
            CardView cardView = cardGo.GetComponent<CardView>();
            Card card = deck[i];
            cardGo.name = card.cardData.cardName;
            cardView.Bind(card);
            instantiatedCards.Add(cardGo);
            cardView.OnCardSelected += SetCurrentSelectedCard;
            RemoveCardFromDeck(card);
        }
    }

    public void PlaceCard()
    {
        if(currentSelectedCard == null)
        {
            logger.Log("No card selected to place.");
            return;
        }

        foreach(var cardGo in instantiatedCards)
        {
            CardView cardView = cardGo.GetComponent<CardView>();
            if(cardView.card == currentSelectedCard)
            {
                cardGo.transform.SetParent(playerScrollContentTransform);
                instantiatedCards.Remove(cardGo);
                playerRevealedCards.Add(cardGo);
                logger.Log("Placed card: " + currentSelectedCard.cardData.cardName + "And added new card to hand.");
                

                Score += cardView.card.cardData.power;
                PlayerScoreChanged?.Invoke(Score);
        
                int localPlayerIndex = (int)NetworkManager.Singleton.LocalClientId;
                UpdatePlayerCardData(localPlayerIndex);
                // clear selected card
                ClearCurrentSelectedCard();

                // display new card in hand
                DisplayPlayrHand(1);
                
                break;
            }
        }
    }

    #region Card Selection Management
    public void SetCurrentSelectedCard(Card card)
    {
        
        if(currentSelectedCard != null)
        {
            if(currentSelectedCard == card)
                return;
            ClearCurrentSelectedCard();
            
        }

        currentSelectedCard = card;
        SelectedCardChanged?.Invoke(true);
        SetSelectedCardVisuals(card);
        logger.Log("Selected Card: " + currentSelectedCard.cardData.cardName);
    }

    public void ClearCurrentSelectedCard()
    {
        currentSelectedCard = null;
        SelectedCardChanged?.Invoke(false);
        ClearSelectedCardVisuals();
        logger.Log("Cleared Selected Card");
    }

     private void SetSelectedCardVisuals(Card card)
    {
        foreach(var cardGo in instantiatedCards)
        {
            CardView cardView = cardGo.GetComponent<CardView>();
            if(cardView == card.cardView)
            {
                cardView.SetSelectedVisuals(true);
            }
            else
            {
                cardView.SetSelectedVisuals(false);
            }
        }
    }
    private void ClearSelectedCardVisuals()
    {
        foreach(var cardGo in instantiatedCards)
        {
            CardView cardView = cardGo.GetComponent<CardView>();
            if(cardView != null)
            {
                cardView.SetSelectedVisuals(false);
            }
        }
    }

    #endregion

    #region Deck Management
    public void GeneratePlayerDeck()
    {
        deck.Clear();
        for(int i = 0; i < maxCardsInDeck; i++)
        {
            int randomIndex = GetRandomInt(0, deckDataSO.cards.Count);
            var card = new Card(deckDataSO.cards[randomIndex]);
            deck.Add(card);
            //logger.Log("Added card: " + card.ToString() + " to player deck.");
            
        }
        PlayerDeckGenerated?.Invoke(initalCardsInHand);
        //logger.Log("Player deck generated with " + deck.Count + " cards.");
    }

    public void RemoveCardFromDeck(Card card)
    {
        deck.Remove(card);
        PlayerDeckUpdated?.Invoke(deck.Count);
        logger.Log("Removed card: " + card.ToString() + " from player deck.");
    }

    private int GetRandomInt(int min, int max)
    {
        return UnityEngine.Random.Range(min, max);
    }

    public List<Card> GetPlayerDeck()
    {
        return deck;
    }

    #endregion

    #region Reveal Card Management
    public void UpdatePlayerCardData(int playerIndex)
    {
        List<int> cardIds = GetPlacedCardIds();
        playerCardData[playerIndex] = new List<int>(cardIds);
    }

    public List<int> GetPlacedCardIds(int playerIndex)
    {
        if(playerCardData.ContainsKey(playerIndex))
        {
            logger.Log($"Retrieved {playerCardData[playerIndex].Count} cards for player {playerIndex}");
            return new List<int>(playerCardData[playerIndex]);
        }
        
        logger.LogWarning($"No card data found for player {playerIndex}");
        return new List<int>();
    }

    public void RequestPlacedCard()
    {
        int localIndex = (int)NetworkManager.Singleton.LocalClientId;
         List<int> temp = new List<int>();
        foreach(var cardGo in playerRevealedCards)
        {
            CardView cardView = cardGo.GetComponent<CardView>();
            if(cardView != null)
            {
                temp.Add(cardView.card.cardData.id);
            }
            
        }
        RevealCardsEventData enetData = new RevealCardsEventData
        {
            playerIndex = localIndex,
            cardIds = temp,
        };
        var eventWrapper = new GameStateEvent
        {
            action = ResourceHandler.RevealCardsEvent,
            data = JsonConvert.SerializeObject(enetData)
        };

        string eventDataJson = JsonConvert.SerializeObject(eventWrapper);

        GameManager.Instance.RequestRevealServerRpc(eventDataJson);
    }
     public List<int> GetPlacedCardIds()
    {
        List<int> temp = new List<int>();
        foreach(var cardGo in playerRevealedCards)
        {
            CardView cardView = cardGo.GetComponent<CardView>();
            if(cardView != null)
            {
                temp.Add(cardView.card.cardData.id);
            }
            
        }
        return temp;
    }

    public void SetPlayerCardData(int playerIndex, List<int> cardIds)
    {
        playerCardData[playerIndex] = new List<int>(cardIds);
        logger.Log($"Set card data for player {playerIndex}: {cardIds.Count} cards");
    }

    public void ClearPlayerCardData(int playerIndex)
    {
        if(playerCardData.ContainsKey(playerIndex))
        {
            playerCardData.Remove(playerIndex);
            logger.Log($"Cleared card data for player {playerIndex}");
        }
    }

    void SetRevealCardsForOpponents(RevealCardsEventData revealData)
    {
        int localPlayerIndex = (int)NetworkManager.Singleton.LocalClientId;


        //SetPlayerCardData(revealData.playerIndex,revealData.cardIds);

        
        if(revealData.playerIndex == localPlayerIndex)
        {
            logger.Log($"Ignoring reveal event - this is my own cards");
            return;
        }


        int localScore = 0;
        foreach(int cardId in revealData.cardIds)
        {
            // check if already displayed
            if (displayedOpponentCardIds.Contains(cardId))
            {
                logger.Log($"Card {cardId} already displayed for opponent");
                continue;
            }

            //find the card
            Card card = FindCardById(cardId);
            
            GameObject opponentCardGo = Instantiate(cradPrefab,opponentScrollContentTransform);
            CardView cardView = opponentCardGo.GetComponent<CardView>();
            opponentCardGo.name = card.cardData.cardName;
            cardView.Bind(card);

            localScore += card.cardData.power;

            opponentRevealedCards.Add(opponentCardGo);
            displayedOpponentCardIds.Add(cardId);

            logger.Log($"Displayed opponent card: {card.cardData.cardName}");
        }
        OpponentScoreChanged?.Invoke(localScore);


    }

    private Card FindCardById(int id)
    {
        foreach(var card in deckDataSO.cards)
        {
            if(card.id == id)
            {
                return new Card(card);
            }
        }
        return null;
    }

    public void RemoveOpponentCard(int cardId)
    {
        foreach(var cardGo in opponentRevealedCards)
        {
            CardView cardView = cardGo.GetComponent<CardView>();
            if(cardId == cardView.card.cardData.id)
            {
                opponentRevealedCards.Remove(cardGo);
                displayedOpponentCardIds.Remove(cardView.card.cardData.id);
                Destroy(cardGo);
                return;
            }
            
        }
    }

    public void ClearOpponentCards()
    {
        foreach(var cardGo in opponentRevealedCards)
        {
            Destroy(cardGo);
        }
        opponentRevealedCards.Clear();
        displayedOpponentCardIds.Clear();
    }

    #endregion
   
   void HandleGameStateChanged(string json)
    {
        var deEvent = JsonConvert.DeserializeObject<GameStateEvent>(json);

        switch (deEvent.action)
        {
            case ResourceHandler.GameStartEvent:
                logger.Log("GameStart event received - generating deck");
                GeneratePlayerDeck();
                break;
           
            case ResourceHandler.EndTurnEvent:
                var turnEndData = JsonConvert.DeserializeObject<EndTurnEventData>(deEvent.data);
                
                if(turnEndData.playerIndex == GameManager.Instance.ActivePlayerIndex.Value)
                {
                    ClearCurrentSelectedCard();
                }
                break;
            case ResourceHandler.RevealCardsEvent:
                var revealCardData = JsonConvert.DeserializeObject<RevealCardsEventData>(deEvent.data);
                SetRevealCardsForOpponents(revealCardData);
                //GameManager.Instance.RequestRevealServerRpc(json);
                break;
        }
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    void GetRevealCardDataRpc(string json )
    {
        var deEvent = JsonConvert.DeserializeObject<GameStateEvent>(json);
        var revealCardData = JsonConvert.DeserializeObject<RevealCardsEventData>(deEvent.data);
        
    }
}
