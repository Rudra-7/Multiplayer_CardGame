using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json;

public class GameUIManager : MonoBehaviour
{
    [SerializeField] private PlayerHandUIData playerHandUIData;
    [SerializeField] private PlayerButtonsUIData playerButtonsUIData;
    [SerializeField] private InfoUI infoUI;
    [SerializeField] private OpponentUI opponentUI;

    public Logger logger;

    public ulong localPlayerIndex;
    public bool enableButtons;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
       
        HandManager.Instance.PlayerDeckUpdated += UpdatePlayerDeckUI;
        HandManager.Instance.SelectedCardChanged += HandlePlaceCardButton;
        //HandManager.Instance.PlayerScoreChanged += UpdatePlayerScore;
        GameManager.Instance.ScoreUpdate +=UpdateScore;
        

        GameManager.Instance.TurnTimer.OnValueChanged += HandleTimerChange;
        //GameManager.Instance.OnActivePlayerChanged += HandleActivePlayerChanged;
        GameManager.Instance.OnGameStateEventReceived += HandleGameStateChanged;
        

        //button listeners
        playerButtonsUIData.placeCardButton.onClick.AddListener(RequestPlaceCard);
        playerButtonsUIData.endTurnButton.onClick.AddListener(RequestEndTurn);

        if(GameManager.Instance.ActivePlayerIndex.Value == (int)NetworkManager.Singleton.LocalClientId)
        {
            enableButtons = true;
        }


        
    }
    void Awake()
    {
        playerButtonsUIData.placeCardButton.interactable = false;
        playerButtonsUIData.placeCardButton.gameObject.SetActive(false);

       
    }
    void OnDestroy()
    {
        HandManager.Instance.PlayerDeckUpdated -= UpdatePlayerDeckUI;
        HandManager.Instance.SelectedCardChanged -= HandlePlaceCardButton;
        //  HandManager.Instance.PlayerScoreChanged -= UpdatePlayerScore;
        // HandManager.Instance.OpponentScoreChanged -=UpdateOpponentScore;

        playerButtonsUIData.placeCardButton.onClick.RemoveListener(RequestPlaceCard);
        playerButtonsUIData.endTurnButton.onClick.RemoveListener(RequestEndTurn);
        
        GameManager.Instance.TurnTimer.OnValueChanged -= HandleTimerChange;
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void RequestPlaceCard()
    {
        HandManager.Instance.PlaceCard();
    }
    void RequestEndTurn()
    {
        foreach(var card in HandManager.Instance.playerRevealedCards)
        {
            logger.Log(card.transform.name);
        }
        //logger.Log(HandManager.Instance.playerRevealedCards)
        GameManager.Instance.RequestEndTurnRpc();
    }


    private void UpdatePlayerDeckUI(int cardsInDeck)
    {
        playerHandUIData.cardsInDeckText.text = $"Deck: {cardsInDeck} cards left";
    }
    public void UpdateTimerUI(float time)
    {
        int seconds = Mathf.FloorToInt(time);
        infoUI.timerText.text = seconds.ToString()+" sec";
    }

    public void UpdateScore(int SelfScore, int OppoenentScore)
    {
       infoUI.Scoretext.text = "Score: "+SelfScore.ToString(); 
       infoUI.OpponentScoreText.text = "Score: "+OppoenentScore.ToString();
    }

    

    void HandleGameStateChanged(string json)
    {
        var deEvent = JsonConvert.DeserializeObject<GameStateEvent>(json);

        switch (deEvent.action)
        {
            case ResourceHandler.StartTurnEvent:
                var eventData = JsonConvert.DeserializeObject<TurnStartEventData>(deEvent.data);
                ulong localClientId = NetworkManager.Singleton.LocalClientId;
                if(eventData.playerIndex == (int)localClientId)
                {
                    enableButtons = true;
                }
                else
                {
                    enableButtons = false;
                }

                playerButtonsUIData.placeCardButton.interactable = enableButtons;
                playerButtonsUIData.endTurnButton.interactable = enableButtons;
                infoUI.currentPlayerIndexText.text = "Player: " + (eventData.playerIndex + 1).ToString();
                break;
        }
    }



    void HandlePlaceCardButton(bool isCardSelected)
    {
        playerButtonsUIData.placeCardButton.gameObject.SetActive(isCardSelected);
    }

    private void HandleTimerChange(float previousValue, float newValue)
    {
        UpdateTimerUI(newValue);
    }
}

[System.Serializable]
public class PlayerHandUIData
{
    public GameObject handPanel;

    public TMP_Text cardsInDeckText;
    
}

[System.Serializable]
public class PlayerButtonsUIData
{
    [Header("Buttons")]
    public Button endTurnButton;
    public Button placeCardButton;
    
}

[System.Serializable]
public class InfoUI
{
    [Header("Text")]
    public TMP_Text timerText;
    public TMP_Text currentPlayerIndexText;
    public TMP_Text Scoretext;
    public TMP_Text OpponentScoreText;
}

[System.Serializable]
public class OpponentUI
{
    [Header("GameObject")]
    public GameObject opponentPanel;

    [Header("Transforms")]
    public Transform opponentRevealCardTransform;


}
