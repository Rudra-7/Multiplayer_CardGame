using UnityEngine;

public class ResourceHandler
{
    #region  Scenes

    public const string MenuScene = "Menu";
    public const string GameScene = "Game";

    #endregion

    #region Game State Events

    public const string GameStartEvent = "gameStart";
    public const string GameEndEvent = "gameEnd";
    public const string EndTurnEvent = "endTurn";
    public const string RevealCardsEvent= "revealCards";
    public const string StartTurnEvent = "startTurn";

    #endregion
}