using UnityEngine;
using Unity.Netcode;
using System;

public class PlayerManager : NetworkBehaviour
{
    
    public Logger logger;
    public ulong PlayerIndex;

    public int Score;
    public NetworkVariable<bool> EnableInput = new NetworkVariable<bool>(true);

    public event Action<bool> OnPlayerInputChanger;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        GameManager.Instance.OnActivePlayerChanged +=HandleActivePlayerChnaged;
    }
    void Awake()
    {
        
    }
    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        PlayerIndex = NetworkManager.Singleton.LocalClientId;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void SetEnableInputSrverRpc(bool enable)
    {
        EnableInput.Value = enable;
    }

    public bool GetEnableInput()
    {
        return EnableInput.Value;
    }

    public void SetScore(int score)
    {
        Score = score;
    }

    private void HandleActivePlayerChnaged(int activePlayerIndex)
    {
        ulong localIndex = NetworkManager.Singleton.LocalClientId;
        if((int)localIndex == activePlayerIndex)
        {
            SetEnableInputSrverRpc(true);
            OnPlayerInputChanger?.Invoke(true);
        }
        else
        {
            SetEnableInputSrverRpc(false);
            OnPlayerInputChanger?.Invoke(false);
        }

        
    }
}
