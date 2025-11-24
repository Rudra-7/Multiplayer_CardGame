using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class MenuUIManager : MonoBehaviour
{
    public MainMenu mainMenu;

    public void OnEnable()
    {
        
    }

    void Start()
    {
        SessionManager.Instance.SessionJoined += HandleSessionJoined;
        SessionManager.Instance.SessionStarted += HandleSessionStarted;
        SessionManager.Instance.SessionFailed += HandleSessionFailed;
        SessionManager.Instance.PlayerJoinedAction += HandlePlayerJoined;


        mainMenu.warningPanel.SetActive(false);
        mainMenu.loadingPanel.SetActive(false);
        mainMenu.createSessionButton.onClick.AddListener(CreateSession);
        mainMenu.joinSessionButton.onClick.AddListener(JoinSession);
    }

    void OnDisable()
    {
        mainMenu.createSessionButton.onClick.RemoveListener(CreateSession);
        mainMenu.joinSessionButton.onClick.RemoveListener(JoinSession);

        SessionManager.Instance.SessionJoined -= HandleSessionJoined;
        SessionManager.Instance.SessionStarted -= HandleSessionStarted;
        SessionManager.Instance.SessionFailed -= HandleSessionFailed;
        SessionManager.Instance.PlayerJoinedAction -= HandlePlayerJoined;
    }


    public void CreateSession()
    {
        SessionManager.Instance.StartSessionAsHost();
        if(mainMenu.loadingPanel.activeSelf == false)
        {
            mainMenu.loadingPanel.SetActive(true);
            SetLoadingText("Waiting for other player...");
        }
        
    }

    public void JoinSession()
    {
        SessionManager.Instance.DirectJoinSession();
        if(mainMenu.loadingPanel.activeSelf == false)
        {
            mainMenu.loadingPanel.SetActive(true);
            SetLoadingText("Joining Session...");
        }
       
    }

    
     private void SetLoadingText(string message)
    {
        mainMenu.loadingText.text = message;
    }

    public IEnumerator DelayHideLoadingPanel(float delay)
    {
        yield return new WaitForSeconds(delay);
        mainMenu.loadingPanel.SetActive(false);
        mainMenu.warningPanel.SetActive(false);
    }



    
    #region Callbacks

    private void HandleSessionJoined()
    {
        mainMenu.warningPanel.SetActive(false);
       
    }
    private void HandleSessionStarted()
    {
        mainMenu.warningPanel.SetActive(false);
        
    }

    public void HandleSessionFailed(string message)
    {
        mainMenu.warningPanel.SetActive(true);
        mainMenu.wartingText.text = message;
        mainMenu.loadingPanel.SetActive(true);
        SetLoadingText(message);
        StartCoroutine(DelayHideLoadingPanel(5f));

    }

    private void HandlePlayerJoined()
    {
        if(NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.SceneManager.LoadScene(ResourceHandler.GameScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }
    }

    #endregion

   
}

[System.Serializable]
public class MainMenu
{
    [Header("Game Objects")]
    public GameObject menuUIPanel;
    public GameObject hostSessionPanel;
    public GameObject joinSessionPanel;
    public GameObject warningPanel;
    public GameObject loadingPanel;

    [Header("Buttons")]
    public Button createSessionButton;
    public Button joinSessionButton;

    [Header("Texts")]
    public TMP_Text wartingText;
    public TMP_Text loadingText;
}