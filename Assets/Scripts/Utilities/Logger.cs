using UnityEngine;

public class Logger : MonoBehaviour
{
    [SerializeField] private bool showLogs = true;
    //public static Logger Instance;

    public void Log(string message)
    {
        if(!showLogs) return;
        Debug.Log(message);
    }

    public void LogWarning(string message)
    {
        if(!showLogs) return;
        Debug.LogWarning(message);
    }

    public void LogError(string message)
    {
        if(!showLogs) return;
        Debug.LogError(message);
    }
}
