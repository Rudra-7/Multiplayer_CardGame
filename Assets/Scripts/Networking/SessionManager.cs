using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using Unity.Services.Multiplayer;
using Unity.Services.Core;
using Unity.Services.Authentication;
using System;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using Unity.Netcode;

public class SessionManager : MonoBehaviour
{
    public static SessionManager Instance;
    public Logger logger;
    private ISession activeSession;
    
    public  Action SessionStarted;
    public  Action SessionJoined;
    public  Action<string> SessionFailed;
    public Action PlayerJoinedAction;
    public ISession ActiveSession => activeSession;
    

    #region Initialization

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            //DontDestroyOnLoad(gameObject);
        }

        else
        {
            logger.LogWarning("SessionManager instance already exists, destroying duplicate.");
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        InitUnityServices();
    }

    private void OnEnable()
    {
        
    }

    private void OnDisable()
    {
        
    }

    public async void InitUnityServices()
    {
        try
        {
            await UnityServices.InitializeAsync();

            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            logger.Log("Unity Services and Authentication initialized.");
        }
        catch (AuthenticationException e)
        {
            logger.LogError("Authentication error: " + e);
        }
        catch (Exception e)
        {
            logger.LogError("Failed to initialize Unity Services for Editor: " + e);
        }
    }

    #endregion

    #region Session Property Getters and Setters

    public string GetActiveSessionCode()
    {
        if(activeSession == null)
        {
            logger.LogError("[SessionManager] GetActiveSessionCode called but ActiveSession is null!");
            return null;
        }
        logger.Log("[SessionManager] Session code:" + ActiveSession.Code);
        return ActiveSession.Code;
    }

    public string GetActiveSessionID()
    {
        if (ActiveSession == null)
        {
            logger.LogError("[SessionManager] GetActiveSessionID called but ActiveSession is null!");
            return null;
        }
        logger.Log("[SessionManager] Session id:" + ActiveSession.Id);
        return ActiveSession.Id;
    }

    #endregion

    #region Host and Join Sessions

    public async void StartSessionAsHost( )
    {
        string sessionName = "Session_";
        if(ActiveSession != null)
            ActiveSession.PlayerJoined -= OnPlayerJoined;
       
        try
        {
            SessionOptions options = new SessionOptions
            {
                MaxPlayers = 2,
                Name = sessionName,
                IsLocked = false,
                IsPrivate = false
            }.WithRelayNetwork();

            activeSession = await MultiplayerService.Instance.CreateSessionAsync(options);
            logger.Log("Session started as host with Session ID: " + activeSession.Id);
            SessionStarted?.Invoke();
            ActiveSession.PlayerJoined += OnPlayerJoined;
            
        }
        catch (Exception e)
        {
            logger.LogError("Error starting session as host: " + e.Message);
            SessionFailed?.Invoke("Error starting session as host");
        }

    }

    public async void JoinSessionById(string sessionID)
    {
        if(ActiveSession != null)
            ActiveSession.PlayerJoined -= OnPlayerJoined;
        try
        {
            //string sessionCode = GetActiveSessionCode();
            activeSession = await MultiplayerService.Instance.JoinSessionByIdAsync(sessionID);
            logger.Log("Joined session with Session ID: " + activeSession.Id);
            SessionJoined?.Invoke();
            ActiveSession.PlayerJoined += OnPlayerJoined;
        }
        catch (Exception e)
        {
            logger.LogError("Error joining session: " + e.Message);
            SessionFailed?.Invoke("Error joining session");
        }
    }

    public async void DirectJoinSession()
    {
        var querrySessionOption = new QuerySessionsOptions
        {
            Count = 1,
        };
        try
        {
            var queryResult = await MultiplayerService.Instance.QuerySessionsAsync(querrySessionOption);

            if(queryResult.Sessions.Count > 0)
            {
                JoinSessionById(queryResult.Sessions[0].Id);
            }
        }
        catch (Exception e)
        {
            logger.LogError("Error querying sessions: " + e.Message);
            SessionFailed?.Invoke("Error querying sessions");
        }
        
    }

    #endregion

    #region Session Event Methods

    public void OnPlayerJoined(string player)
    {
        PlayerJoinedAction?.Invoke();
        logger.Log("Player joined: " + player);
    }

    #endregion

    #region Helper Methods

    public static string GenerateRandomString()
    {
        int length = 6;
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        char[] result = new char[length];
        for (int i = 0; i < length; i++)
        {
            result[i] = chars[UnityEngine.Random.Range(0, chars.Length)];
        }
        return new string(result);
    }

    #endregion
}
