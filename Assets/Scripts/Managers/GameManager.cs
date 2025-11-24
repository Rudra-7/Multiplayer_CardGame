using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using System.Collections;
using Newtonsoft.Json;


public class GameManager : NetworkBehaviour
{
    public static GameManager Instance { get; private set; }

    public NetworkVariable<float> TurnTimer = new NetworkVariable<float>();
    public NetworkVariable<int> ActivePlayerIndex = new NetworkVariable<int>(); 
    public NetworkVariable<int> CurrentTurn = new NetworkVariable<int>();

    public Logger logger;
    [SerializeField]private int maxTurns = 6;
    [SerializeField]private float turnTimeLimit = 30f;


    private Dictionary<int, List<int>> submittedPlayerCards = new Dictionary<int, List<int>>(); 
    public E_GameState currentGameState;
    public event Action<string> OnGameStateEventReceived;
    public event Action<int> OnActivePlayerChanged;
    public event Action<int,int> ScoreUpdate;
    private Coroutine turnTimerCoroutine;
    void Awake()
    {
        if(Instance == null)
        {
            Instance = this;
            //DontDestroyOnLoad(this.gameObject);
        }
        else
        {
            Destroy(this.gameObject);
        }
        TurnTimer.OnValueChanged += OnNetworkTimerChanged;
        ActivePlayerIndex.OnValueChanged += OnNetworkTurnChanged;
        CurrentTurn.OnValueChanged += OnNetworkCurrentTurnChanged;

        OnGameStateEventReceived += HandleGameStateEvent;
    }
    void Start()
    {
        if(IsHost)
            StartCoroutine(IE_WaitForPlayersAndStartGame());
        //StartTurn(0);
        //currentGameState = E_GameState.GAME_START;
        
    }

    public override void OnDestroy()
    {
        TurnTimer.OnValueChanged -= OnNetworkTimerChanged;
        ActivePlayerIndex.OnValueChanged -= OnNetworkTurnChanged;
    }

    void Update()
    {
    }

    #region Callback Events
    private void OnNetworkTurnChanged(int previousValue, int newValue)
    {
        OnActivePlayerChanged?.Invoke(newValue);
    }

    private void OnNetworkTimerChanged(float previousValue, float newValue)
    {
        //OnTimerChanged?.Invoke(newValue);
    }

    private void OnNetworkCurrentTurnChanged(int previousValue, int newValue)
    {
        
    }
    #endregion
    
    #region Main
    IEnumerator IE_WaitForPlayersAndStartGame()
    {
        while (NetworkManager.Singleton.ConnectedClients.Count < 2)
        {
            yield return new WaitForSeconds(0.5f);
        }
        yield return new WaitForSeconds(1f);
        GameStart();
    }

    void SendGameStateEvent<T>(string action, T data)
    {
        if(!IsHost) return;

        var eventWrapper = new GameStateEvent
        {
            action = action,
            data = JsonConvert.SerializeObject(data)
        };

        string jsonEvent = JsonConvert.SerializeObject(eventWrapper);
        GameStateEventRpc(jsonEvent);
    }
    
    // game started event
    void GameStart()
    {
        if(!IsHost) return;
        var playerIds = new List<int> { 0, 1 };

        var eventData = new GameStartEventData
        {
            playerIds = playerIds,
            totalTurns = maxTurns,
        };

        SendGameStateEvent(ResourceHandler.GameStartEvent, eventData);
        
        // Start first turn
        StartTurn(0);
    }

    // turn started
    public void StartTurn(int playerIndex)
    {
        
        if(!IsHost)
            return;
        //logger.Log("Turn Started");
        ActivePlayerIndex.Value = playerIndex;
        TurnTimer.Value = turnTimeLimit;

        var eventData = new TurnStartEventData
        {
            playerIndex = playerIndex,
            currentTurn = CurrentTurn.Value,
            costAvailable = CurrentTurn.Value
        };

        SendGameStateEvent(ResourceHandler.StartTurnEvent, eventData);

        // Start Timer
        if(turnTimerCoroutine != null)
        {
            StopCoroutine(turnTimerCoroutine);
            turnTimerCoroutine = null;
        }
        turnTimerCoroutine = StartCoroutine(IE_TurnTimerCoroutine());
    }

    private IEnumerator IE_TurnTimerCoroutine()
    {
        while(TurnTimer.Value > 0f)
        {
            
            TurnTimer.Value -= Time.deltaTime;
            yield return null;
        }

        // end turn
        RequestEndTurnRpc();
    }
    
    // end turn
    public void EndTurn()
    {
       //if(!IsHost) return;

       // reveal cards
        HandManager.Instance.RequestPlacedCard();

        // end turn
        var eventData = new EndTurnEventData
        {
            playerIndex = ActivePlayerIndex.Value,
            
        };

        SendGameStateEvent(ResourceHandler.EndTurnEvent, eventData);
        if(turnTimerCoroutine != null)
        {
            StopCoroutine(turnTimerCoroutine);
            turnTimerCoroutine = null;
        }
        

        int nextPlayer = (ActivePlayerIndex.Value == 0) ? 1 : 0;
        StartTurn(nextPlayer);
        
    }

    // private HandManager GetHandManagerForPlayer(int playerIndex)
    // {
    //     HandManager[] allHandManagers = FindObjectsByType<HandManager>(FindObjectsSortMode.None );
    
    //     foreach(var handManager in allHandManagers)
    //     {
    //         if(handManager.PlayerId == (ulong)playerIndex)
    //         {
    //             logger.Log($"[SERVER] Found HandManager for player {playerIndex}");
    //             return handManager;
    //         }
    //     }
        
    //     logger.LogError($"[SERVER] HandManager for player {playerIndex} not found!");
    //     return null;
    // }
    
    // revela cards

    public void RevealCards(int playerIndex, List<int> cardIds)
    {
        if(!IsHost) return;
        
        var eventData = new RevealCardsEventData
        {
            playerIndex = playerIndex,
            cardIds = cardIds,
        };

        SendGameStateEvent(ResourceHandler.RevealCardsEvent,eventData);
        
    }


    //End Game
    void EndGame(int p1Score, int p2Score)
    {
        if (!IsServer) return;

        int winnerId = p1Score > p2Score ? 0 : (p2Score > p1Score ? 1 : -1);

        var eventData = new GameEndEventdata
        {
            winerPlayerId = winnerId,
            finalScores = new List<int> { p1Score, p2Score },
        };

        SendGameStateEvent(ResourceHandler.GameEndEvent, eventData);
    }

   

    #endregion

    #region Event Handlers

    void HandleGameStateEvent(string json)
    {
        var deEvent = JsonConvert.DeserializeObject<GameStateEvent>(json);

        switch (deEvent.action)
        {
            case ResourceHandler.GameStartEvent:
                var startData = JsonConvert.DeserializeObject<GameStartEventData>(deEvent.data);
                logger.Log($"Game started with {startData.playerIds.Count} players");
                break;
                
            case ResourceHandler.StartTurnEvent:
                var turnData = JsonConvert.DeserializeObject<TurnStartEventData>(deEvent.data);
                logger.Log($"Turn {turnData.currentTurn} started for Player {turnData.playerIndex}");
                break;
                
            case ResourceHandler.EndTurnEvent:
                var endTurnData = JsonConvert.DeserializeObject<TurnStartEventData>(deEvent.data);
                logger.Log($"Player {endTurnData.playerIndex} ended turn");
                break;
                
            case ResourceHandler.RevealCardsEvent:
                var revealData = JsonConvert.DeserializeObject<RevealCardsEventData>(deEvent.data);
                logger.Log($"Revealing cards for turn {revealData.cardIds}");
                break;
                
                
            case ResourceHandler.GameEndEvent:
                var endData = JsonConvert.DeserializeObject<GameEndEventdata>(deEvent.data);
                logger.Log($"Game ended. Winner: {endData.winerPlayerId}");
                break;
        }
    }

    void UpdateScore()
    {
        int selfScore = 0;
        int oppoScore = 0;
        foreach(var cardgo in HandManager.Instance.playerRevealedCards)
        {
            CardView cardView = cardgo.GetComponent<CardView>();
            selfScore +=cardView.card.cardData.power;
            
        }
        foreach(var cardgo in HandManager.Instance.opponentRevealedCards)
        {
            CardView cardView = cardgo.GetComponent<CardView>();
            oppoScore +=cardView.card.cardData.power;
            
        }

        ScoreUpdate?.Invoke(selfScore,oppoScore);
    }

    #endregion

    #region RPC functions

    [Rpc(SendTo.Everyone)]
    void GameStateEventRpc(string jsonEvent)
    {
        //logger.Log($"Recived game state event {jsonEvent}");
        
        OnGameStateEventReceived?.Invoke(jsonEvent);
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Everyone)]
    public void RequestEndTurnRpc()
    {
        
        EndTurn();
        UpdateScore();
        
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RequestRevealServerRpc(string jsonEvent)
    {
        var deEvent = JsonConvert.DeserializeObject<GameStateEvent>(jsonEvent);

        switch (deEvent.action)
        {
            case ResourceHandler.RevealCardsEvent:
                var eventData = JsonConvert.DeserializeObject<RevealCardsEventData>(deEvent.data);
                RevealCards(eventData.playerIndex, eventData.cardIds);
                break;
        }
        
    }
    

    #endregion



    
}
