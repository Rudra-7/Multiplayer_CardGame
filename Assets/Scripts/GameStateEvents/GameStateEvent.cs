using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class GameStateEvent
{
    public string action;
    public string data; // specific data for every gamestate
}

[System.Serializable]
public class GameStartEventData
{
    public List<int> playerIds;
    public int totalTurns;
}

[System.Serializable]
public class TurnStartEventData
{
    public int playerIndex;
    public int currentTurn;
    public int costAvailable;
}

[System.Serializable]
public class EndTurnEventData
{
    public int playerIndex;
}

[System.Serializable]
public class RevealCardsEventData
{
    public int playerIndex;
    public List<int> cardIds;
}

[System.Serializable]
public class GameEndEventdata
{
    public int winerPlayerId;
    public List<int> finalScores;
}
